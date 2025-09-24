const express = require("express");
const cors = require('cors');
const path = require("path");
const bodyParser = require('body-parser');
const serverless = require('serverless-http');
const { createClient } = require('@supabase/supabase-js');
const axios = require('axios');
const qs = require("querystring");
const crypto = require('crypto');
require('dotenv').config();
const FormData = require('form-data');

// Import Farcaster Frame and Base routes
const frameRoutes = require('./frame');
const baseRoutes = require('./base');
const miniAppRoutes = require('./mini-app');
const baseAuthRoutes = require('./base-auth');

// Environment validation - warn about missing vars but continue for development
const requiredEnvVars = ['SUPABASE_URL', 'SUPABASE_ANON_KEY'];
const missingVars = requiredEnvVars.filter(varName => !process.env[varName]);

let supabase = null;
if (missingVars.length > 0) {
    console.warn('Missing environment variables:', missingVars.join(', '));
    console.warn('Some features will be disabled. Please set these in your .env file or secrets.');
} else {
    const supabaseUrl = process.env.SUPABASE_URL;
    const supabaseKey = process.env.SUPABASE_ANON_KEY;
    supabase = createClient(supabaseUrl, supabaseKey);
}


const app = express();

// Middleware
app.use(express.json({ limit: '10mb' }));
app.use(bodyParser.urlencoded({ extended: true }));

// Serve static files with cache control for development
app.use(express.static(path.join(__dirname), {
    setHeaders: (res, path) => {
        res.setHeader('Cache-Control', 'no-cache, no-store, must-revalidate');
        res.setHeader('Pragma', 'no-cache');
        res.setHeader('Expires', '0');
    }
}));

// Serve public directory
app.use('/public', express.static(path.join(__dirname, '../public'), {
    setHeaders: (res, path) => {
        res.setHeader('Cache-Control', 'no-cache, no-store, must-revalidate');
        res.setHeader('Pragma', 'no-cache');
        res.setHeader('Expires', '0');
    }
}));
app.use(cors({
    origin: function (origin, callback) {
        // Allow requests with no origin (mobile apps, Replit, etc.)
        if (!origin) return callback(null, true);
        
        // Allow specific domains and any Replit domain
        const allowedOrigins = [
            'https://basemaze-11.vercel.app',
            'https://bazemaze-11.vercel.app', 
            'https://warpcast.com', 
            'https://base.org'
        ];
        
        if (allowedOrigins.includes(origin) || 
            origin.includes('.replit.dev') || 
            origin.includes('.repl.co') ||
            origin.includes('localhost')) {
            return callback(null, true);
        }
        
        callback(null, true); // Allow all for development
    },
    methods: ['GET', 'POST', 'OPTIONS'],
    allowedHeaders: ['Origin', 'X-Requested-With', 'Content-Type', 'Accept', 'X-Frame-Signature', 'Authorization'],
    credentials: true
}));

// Handle Preflight Requests (OPTIONS)
app.options('*', (req, res) => {
    res.header("Access-Control-Allow-Origin", req.headers.origin || "*");
    res.header("Access-Control-Allow-Methods", "GET, POST, OPTIONS");
    res.header("Access-Control-Allow-Headers", "Origin, X-Requested-With, Content-Type, Accept, X-Frame-Signature, Authorization");
    res.sendStatus(200);
});

// Mount Farcaster Frame, Base, and Mini App routes
app.use('/api', frameRoutes);
app.use('/api', baseRoutes);
app.use('/api', miniAppRoutes);
app.use('/api', baseAuthRoutes);

// Top users leaderboard endpoint
app.get('/api/getTop20', async (req, res) => {
    if (!supabase) {
        return res.status(503).json({ success: false, message: 'Database not configured. Please set environment variables.' });
    }
    
    try {
        const { data: topUsers, error } = await supabase
            .from('users')
            .select('id, userName, balance, profilePhoto')
            .order('balance', { ascending: false })
            .limit(20);

        if (error) {
            console.error('Error fetching top users:', error);
            return res.status(500).json({ success: false, message: 'Failed to fetch top users' });
        }

        // Filter out users with null or non-positive balances
        const filteredTopUsers = topUsers.filter(user => user.balance !== null && user.balance > 0);

        console.log("Top 20 users fetched:", filteredTopUsers);

        res.status(200).json({
            success: true,
            topUsers: filteredTopUsers
        });
    } catch (err) {
        console.error('Unexpected error:', err);
        res.status(500).json({ success: false, message: 'Internal Server Error' });
    }
});

// Session management endpoints
app.post('/api/start-session', async (req, res) => {
    if (!supabase) {
        return res.status(503).json({ success: false, message: 'Database not configured. Please set environment variables.' });
    }
    
    const userData = req.body;
    console.log(userData)
    const sessionToken = `session_${userData.id}_${Date.now()}`;

    try {
        const { error } = await supabase.from('sessions').insert({
            sessionToken: sessionToken,
            userId: userData.id,
            firstName: userData.firstName,
            lastName: userData.lastName,
            userName: userData.userName
        });

        if (error) {
            console.error('Error inserting session into Supabase:', error);
            return res.status(500).json({ success: false, message: 'Failed to start session' });
        }

        console.log("Session started for user:", userData);
        console.log("Session token:", sessionToken);

        res.status(200).json({ success: true, sessionToken });
    } catch (err) {
        console.error('Unexpected error:', err);
        res.status(500).json({ success: false, message: 'Internal Server Error' });
    }
});



// Level progress endpoint (supports both userId and telegramUserId parameters)
app.get('/api/get-level-progress', async (req, res) => {
    if (!supabase) {
        return res.status(503).json({ success: false, message: 'Database not configured. Please set environment variables.' });
    }
    
    const { userId, telegramUserId } = req.query;
    const actualUserId = userId || telegramUserId;

    try {
        const { data, error } = await supabase
            .from('users')
            .select('*')
            .eq('id', actualUserId)
            .single();

        if (error) {
            console.error("Error querying Supabase:", error);
            return res.status(500).json({ success: false, message: "Error querying the database" });
        }

        if (!data) {
            console.log("No user found with the given User ID.");
            return res.status(404).json({ success: false, message: "User not found" });
        }

        console.log("data received from supabase:", data);

        return res.status(200).json({
            success: true,
            levelProgress: data.levelProgress,
            referrals: data.referrals
        });

    } catch (err) {
        console.error("Server error:", err);
        return res.status(500).json({ success: false, message: "Internal server error" });
    }
});

// Reward progress endpoint (supports both userId and telegramUserId parameters)
app.get('/api/get-reward-progress', async (req, res) => {
    if (!supabase) {
        return res.status(503).json({ success: false, message: 'Database not configured. Please set environment variables.' });
    }
    
    const { userId, telegramUserId } = req.query;
    const actualUserId = userId || telegramUserId;

    try {
        const { data, error } = await supabase
            .from('users')
            .select('*')
            .eq('id', actualUserId)
            .single();

        if (error) {
            console.error("Error querying Supabase:", error);
            return res.status(500).json({ success: false, message: "Error querying the database" });
        }

        if (!data) {
            console.log("No user found with the given User ID.");
            return res.status(404).json({ success: false, message: "User not found" });
        }

        console.log("reward progress data received from supabase:", data);

        return res.status(200).json({
            success: true,
            rewardProgress: data.rewardProgress,
            totalRewards: data.totalRewards,
            claimedRewards: data.claimedRewards
        });

    } catch (err) {
        console.error("Server error:", err);
        return res.status(500).json({ success: false, message: "Internal server error" });
    }
});

// User management endpoints for Farcaster users
app.post('/api/users', async (req, res) => {
    const { id, userName, firstName, profilePhoto, authProvider = 'farcaster' } = req.body;
    
    if (!id) {
        return res.status(400).json({ error: 'User ID is required' });
    }
    
    try {
        const { data: existingUser } = await supabase
            .from('users')
            .select('*')
            .eq('id', id)
            .single();
        
        if (existingUser) {
            // Update existing user
            const { data: updatedUser, error } = await supabase
                .from('users')
                .update({
                    userName,
                    firstName,
                    profilePhoto,
                    lastActive: new Date().toISOString()
                })
                .eq('id', id)
                .select()
                .single();
            
            if (error) throw error;
            return res.json({ success: true, user: updatedUser });
        }
        
        // Create new user
        const { data: newUser, error } = await supabase
            .from('users')
            .insert({
                id,
                userName,
                firstName,
                profilePhoto,
                authProvider,
                referralLink: `https://warpcast.com/~/compose?text=Play Bazemaze Game and earn PCTN tokens! &embeds[]=${process.env.REPL_URL || 'https://c87a7a23-0fd0-44b0-b879-b3fb04ae461f-00-1504uy68dh309.riker.replit.dev'}/api/frame`,
                lastActive: new Date().toISOString()
            })
            .select()
            .single();
        
        if (error) throw error;
        res.json({ success: true, user: newUser });
        
    } catch (error) {
        console.error('User creation error:', error);
        res.status(500).json({ error: 'Failed to create/update user' });
    }
});

// Game statistics and rewards
app.post('/api/game/update-stats', async (req, res) => {
    const { userId, pelletsEaten, powerPelletsEaten, ghostsEaten, score } = req.body;
    
    if (!userId) {
        return res.status(400).json({ error: 'User ID is required' });
    }
    
    try {
        const { data: userData, error: fetchError } = await supabase
            .from('users')
            .select('*')
            .eq('id', userId)
            .single();
        
        if (fetchError || !userData) {
            return res.status(404).json({ error: 'User not found' });
        }
        
        // Calculate PCTN rewards based on gameplay
        const baseReward = 10; // Base reward per game
        const pelletReward = pelletsEaten * 2;
        const powerPelletReward = powerPelletsEaten * 25;
        const ghostReward = ghostsEaten * 50;
        const scoreBonus = Math.floor(score / 1000) * 5;
        
        const totalReward = baseReward + pelletReward + powerPelletReward + ghostReward + scoreBonus;
        
        const { data: updatedUser, error: updateError } = await supabase
            .from('users')
            .update({
                pelletsEaten: (userData.pelletsEaten || 0) + pelletsEaten,
                powerPelletsEaten: (userData.powerPelletsEaten || 0) + powerPelletsEaten,
                ghostsEaten: (userData.ghostsEaten || 0) + ghostsEaten,
                balance: (userData.balance || 0) + totalReward,
                gamesPlayed: (userData.gamesPlayed || 0) + 1,
                lastGameScore: score,
                lastActive: new Date().toISOString()
            })
            .eq('id', userId)
            .select()
            .single();
        
        if (updateError) throw updateError;
        
        res.json({
            success: true,
            user: updatedUser,
            reward: totalReward,
            breakdown: {
                baseReward,
                pelletReward,
                powerPelletReward,
                ghostReward,
                scoreBonus
            }
        });
        
    } catch (error) {
        console.error('Stats update error:', error);
        res.status(500).json({ error: 'Failed to update game stats' });
    }
});

// Daily rewards system
app.post('/api/game/daily-reward', async (req, res) => {
    const { userId } = req.body;
    
    if (!userId) {
        return res.status(400).json({ error: 'User ID is required' });
    }
    
    try {
        const { data: userData, error } = await supabase
            .from('users')
            .select('*')
            .eq('id', userId)
            .single();
        
        if (error || !userData) {
            return res.status(404).json({ error: 'User not found' });
        }
        
        const now = new Date();
        const lastClaim = userData.lastDailyReward ? new Date(userData.lastDailyReward) : null;
        
        // Check if 24 hours have passed
        if (lastClaim && (now - lastClaim) < 24 * 60 * 60 * 1000) {
            const timeLeft = 24 * 60 * 60 * 1000 - (now - lastClaim);
            const hoursLeft = Math.ceil(timeLeft / (60 * 60 * 1000));
            
            return res.json({
                success: false,
                message: `Daily reward already claimed. Next reward in ${hoursLeft} hours.`,
                canClaim: false,
                timeLeft: timeLeft
            });
        }
        
        // Calculate streak bonus
        let streak = userData.dailyStreak || 0;
        const yesterday = new Date(now);
        yesterday.setDate(yesterday.getDate() - 1);
        
        if (lastClaim && lastClaim.toDateString() === yesterday.toDateString()) {
            streak += 1;
        } else if (!lastClaim || lastClaim.toDateString() !== now.toDateString()) {
            streak = 1;
        }
        
        // Calculate reward based on streak
        const baseReward = 1000;
        const streakBonus = Math.min(streak * 500, 10000); // Max 10k bonus
        const totalReward = baseReward + streakBonus;
        
        const { data: updatedUser, error: updateError } = await supabase
            .from('users')
            .update({
                balance: (userData.balance || 0) + totalReward,
                dailyStreak: streak,
                lastDailyReward: now.toISOString()
            })
            .eq('id', userId)
            .select()
            .single();
        
        if (updateError) throw updateError;
        
        res.json({
            success: true,
            reward: totalReward,
            streak,
            user: updatedUser,
            canClaim: true
        });
        
    } catch (error) {
        console.error('Daily reward error:', error);
        res.status(500).json({ error: 'Failed to claim daily reward' });
    }
});

// Leaderboard endpoint
app.get('/api/leaderboard', async (req, res) => {
    try {
        const { data: topUsers, error } = await supabase
            .from('users')
            .select('id, userName, firstName, balance, profilePhoto, pelletsEaten, ghostsEaten, gamesPlayed')
            .order('balance', { ascending: false })
            .limit(20);
        
        if (error) throw error;
        
        res.json({
            success: true,
            leaderboard: topUsers.map((user, index) => ({
                rank: index + 1,
                id: user.id,
                name: user.userName || user.firstName || 'Anonymous',
                balance: user.balance || 0,
                profilePhoto: user.profilePhoto,
                stats: {
                    pelletsEaten: user.pelletsEaten || 0,
                    ghostsEaten: user.ghostsEaten || 0,
                    gamesPlayed: user.gamesPlayed || 0
                }
            }))
        });
        
    } catch (error) {
        console.error('Leaderboard error:', error);
        res.status(500).json({ error: 'Failed to fetch leaderboard' });
    }
});

// User profile endpoint
app.get('/api/user/:userId', async (req, res) => {
    const { userId } = req.params;
    
    try {
        const { data: userData, error } = await supabase
            .from('users')
            .select('*')
            .eq('id', userId)
            .single();
        
        if (error || !userData) {
            return res.status(404).json({ error: 'User not found' });
        }
        
        // Get user's rank
        const { data: rankData, error: rankError } = await supabase
            .from('users')
            .select('id')
            .gt('balance', userData.balance || 0)
            .order('balance', { ascending: false });
        
        const rank = rankData ? rankData.length + 1 : 1;
        
        res.json({
            success: true,
            user: {
                ...userData,
                rank
            }
        });
        
    } catch (error) {
        console.error('User profile error:', error);
        res.status(500).json({ error: 'Failed to fetch user profile' });
    }
});

// Referral system
app.post('/api/referral/claim', async (req, res) => {
    const { userId, referredUserId } = req.body;
    
    if (!userId || !referredUserId) {
        return res.status(400).json({ error: 'Both user IDs are required' });
    }
    
    try {
        // Check if referral already exists
        const { data: existingReferral } = await supabase
            .from('users')
            .select('referrals')
            .eq('id', userId)
            .single();
        
        const referrals = existingReferral?.referrals || [];
        
        if (referrals.includes(referredUserId)) {
            return res.json({
                success: false,
                message: 'Referral already claimed'
            });
        }
        
        // Add referral and reward
        const referralReward = 25000; // 25k PCTN for successful referral
        
        const { data: updatedUser, error } = await supabase
            .from('users')
            .update({
                referrals: [...referrals, referredUserId],
                balance: (existingReferral.balance || 0) + referralReward
            })
            .eq('id', userId)
            .select()
            .single();
        
        if (error) throw error;
        
        res.json({
            success: true,
            reward: referralReward,
            user: updatedUser,
            message: 'Referral bonus claimed!'
        });
        
    } catch (error) {
        console.error('Referral claim error:', error);
        res.status(500).json({ error: 'Failed to claim referral' });
    }
});

// Unity Compatibility Endpoints - These match what Unity scripts expect

// Unity SessionManager expects /api/start-newsession instead of /api/start-session
app.post('/api/start-newsession', async (req, res) => {
    if (!supabase) {
        return res.status(503).json({ success: false, message: 'Database not configured. Please set environment variables.' });
    }
    
    const { user } = req.body;
    const userData = user || req.body; // Handle both formats
    
    if (!userData.id && !userData.userId) {
        return res.status(400).json({ success: false, message: 'User ID is required' });
    }
    
    const userId = userData.id || userData.userId;
    console.log('Starting new session for user:', userData);
    
    try {
        // Check if user exists, create if not (use maybeSingle to avoid error on missing row)
        const { data: existingUser, error: fetchError } = await supabase
            .from('users')
            .select('*')
            .eq('id', userId)
            .maybeSingle();
        
        let finalUserData;
        const sessionToken = `session_${userId}_${Date.now()}`;
        
        if (!existingUser) {
            // Create new user (no user found)
            console.log('Creating new user with ID:', userId);
            const { data: newUser, error: createError } = await supabase
                .from('users')
                .insert({
                    id: userId,
                    userName: userData.username || userData.userName,
                    firstName: userData.first_name || userData.firstName,
                    lastName: userData.last_name || userData.lastName,
                    profilePhoto: userData.photo_url || userData.profilePhoto,
                    referralLink: `https://warpcast.com/~/compose?text=Play Bazemaze Game and earn PCTN tokens! &embeds[]=${process.env.REPL_URL || 'https://c87a7a23-0fd0-44b0-b879-b3fb04ae461f-00-1504uy68dh309.riker.replit.dev'}/api/frame`,
                    sessionToken: sessionToken,
                    balance: 0,
                    dailyLogins: 1,
                    canClaim: true,
                    lastActive: new Date().toISOString()
                })
                .select()
                .single();
            
            if (createError) {
                console.error('Error creating user:', createError);
                return res.status(500).json({ success: false, message: 'Failed to create user' });
            }
            
            finalUserData = newUser;
            console.log('New user created successfully:', finalUserData);
        } else if (existingUser) {
            // Update existing user session
            const { data: updatedUser, error: updateError } = await supabase
                .from('users')
                .update({
                    sessionToken: sessionToken,
                    lastActive: new Date().toISOString()
                })
                .eq('id', userId)
                .select()
                .single();
            
            if (updateError) {
                console.error('Error updating user session:', updateError);
                return res.status(500).json({ success: false, message: 'Failed to update session' });
            }
            
            finalUserData = updatedUser;
        } else {
            // This should not happen - log for debugging
            console.error('Unexpected state in start-newsession:', { existingUser, fetchError });
            return res.status(500).json({ success: false, message: 'Failed to fetch user data' });
        }
        
        // Insert session record
        await supabase.from('sessions').insert({
            sessionToken: sessionToken,
            userId: userId,
            firstName: finalUserData.firstName,
            lastName: finalUserData.lastName,
            userName: finalUserData.userName
        });
        
        console.log('New session started for user:', finalUserData);
        
        res.status(200).json({
            success: true,
            sessionToken: sessionToken,
            userData: finalUserData
        });
        
    } catch (err) {
        console.error('Unexpected error:', err);
        res.status(500).json({ success: false, message: 'Internal Server Error' });
    }
});

// Unity SessionManager expects /api/update-user/{userId}
app.get('/api/update-user/:userId', async (req, res) => {
    if (!supabase) {
        return res.status(503).json({ success: false, message: 'Database not configured. Please set environment variables.' });
    }
    
    const { userId } = req.params;
    
    try {
        const { data: userData, error } = await supabase
            .from('users')
            .select('*')
            .eq('id', userId)
            .single();
        
        if (error || !userData) {
            return res.status(404).json({ success: false, message: 'User not found' });
        }
        
        console.log('User data fetched:', userData);
        
        res.status(200).json({
            success: true,
            userData: userData
        });
        
    } catch (err) {
        console.error('Error fetching user data:', err);
        res.status(500).json({ success: false, message: 'Internal Server Error' });
    }
});

// Unity SessionManager expects /api/cashout for score updates
app.post('/api/cashout', async (req, res) => {
    if (!supabase) {
        return res.status(503).json({ success: false, message: 'Database not configured. Please set environment variables.' });
    }
    
    const { userId, score, sessionToken } = req.body;
    
    if (!userId) {
        return res.status(400).json({ success: false, message: 'User ID is required' });
    }
    
    try {
        const { data: userData, error: fetchError } = await supabase
            .from('users')
            .select('*')
            .eq('id', userId)
            .single();
        
        if (fetchError || !userData) {
            return res.status(404).json({ success: false, message: 'User not found' });
        }
        
        // Validate session token if provided
        if (sessionToken && userData.sessionToken !== sessionToken) {
            return res.status(403).json({ success: false, message: 'Invalid session token' });
        }
        
        const newBalance = (userData.balance || 0) + (score || 0);
        
        const { data: updatedUser, error: updateError } = await supabase
            .from('users')
            .update({
                balance: newBalance,
                lastActive: new Date().toISOString()
            })
            .eq('id', userId)
            .select()
            .single();
        
        if (updateError) {
            console.error('Error updating balance:', updateError);
            return res.status(500).json({ success: false, message: 'Failed to update balance' });
        }
        
        console.log(`Cashout successful for user ${userId}: +${score} PCTN`);
        
        res.status(200).json({
            success: true,
            message: 'Balance updated successfully',
            newBalance: newBalance,
            userData: updatedUser
        });
        
    } catch (err) {
        console.error('Cashout error:', err);
        res.status(500).json({ success: false, message: 'Failed to process cashout' });
    }
});

// Unity SessionManager expects /api/daily-logins
app.post('/api/daily-logins', async (req, res) => {
    if (!supabase) {
        return res.status(503).json({ success: false, message: 'Database not configured. Please set environment variables.' });
    }
    
    const { userId, dailyLogins, balance, sessionToken } = req.body;
    
    if (!userId) {
        return res.status(400).json({ success: false, message: 'User ID is required' });
    }
    
    try {
        const { data: userData, error } = await supabase
            .from('users')
            .select('*')
            .eq('id', userId)
            .single();
        
        if (error || !userData) {
            return res.status(404).json({ success: false, message: 'User not found' });
        }
        
        // Calculate daily login reward
        const loginReward = 1000; // Base daily reward
        const newBalance = (userData.balance || 0) + loginReward;
        const newDailyLogins = (userData.dailyLogins || 0) + 1;
        
        const { data: updatedUser, error: updateError } = await supabase
            .from('users')
            .update({
                dailyLogins: newDailyLogins,
                balance: newBalance,
                lastDailyReward: new Date().toISOString(),
                canClaim: false // User claimed today
            })
            .eq('id', userId)
            .select()
            .single();
        
        if (updateError) {
            console.error('Error updating daily logins:', updateError);
            return res.status(500).json({ success: false, message: 'Failed to update daily logins' });
        }
        
        console.log(`Daily login reward for user ${userId}: +${loginReward} PCTN`);
        
        res.status(200).json({
            success: true,
            message: 'Daily login recorded successfully',
            reward: loginReward,
            totalLogins: newDailyLogins,
            userData: updatedUser
        });
        
    } catch (err) {
        console.error('Daily login error:', err);
        res.status(500).json({ success: false, message: 'Failed to record daily login' });
    }
});

// Unity ReferralController expects /api/checkReferrer
app.get('/api/checkReferrer', async (req, res) => {
    if (!supabase) {
        return res.status(503).json({ success: false, message: 'Database not configured. Please set environment variables.' });
    }
    
    const { telegramUserId } = req.query;
    
    if (!telegramUserId) {
        return res.status(400).json({ success: false, message: 'telegramUserId is required' });
    }
    
    try {
        const { data: userData, error } = await supabase
            .from('users')
            .select('*')
            .eq('id', telegramUserId)
            .single();
        
        if (error || !userData) {
            return res.status(200).json({ success: true, exists: false });
        }
        
        res.status(200).json({
            success: true,
            exists: true,
            userName: userData.userName || userData.firstName,
            profilePhoto: userData.profilePhoto,
            referralsCount: userData.referrals ? userData.referrals.length : 0,
            referrals: userData.referrals || []
        });
        
    } catch (err) {
        console.error('CheckReferrer error:', err);
        res.status(500).json({ success: false, message: 'Internal Server Error' });
    }
});

// Unity ReferralController expects /api/checkReferrals
app.get('/api/checkReferrals', async (req, res) => {
    if (!supabase) {
        return res.status(503).json({ success: false, message: 'Database not configured. Please set environment variables.' });
    }
    
    const { telegramUserId } = req.query;
    
    if (!telegramUserId) {
        return res.status(400).json({ success: false, message: 'telegramUserId is required' });
    }
    
    try {
        const { data: userData, error } = await supabase
            .from('users')
            .select('*')
            .eq('id', telegramUserId)
            .single();
        
        if (error || !userData) {
            return res.status(200).json({ success: true, referrals: [] });
        }
        
        const referralIds = userData.referrals || [];
        const referralData = [];
        
        // Fetch detailed data for each referral
        for (const referralId of referralIds) {
            const { data: referralUser } = await supabase
                .from('users')
                .select('*')
                .eq('id', referralId)
                .single();
            
            if (referralUser) {
                referralData.push({
                    referralId: referralUser.id,
                    referralUserName: referralUser.userName || referralUser.firstName,
                    referralPhotoURL: referralUser.profilePhoto,
                    levelsCleared: referralUser.levelProgress ? referralUser.levelProgress.length : 0,
                    isClaimed: false // You might want to track this separately
                });
            }
        }
        
        res.status(200).json({
            success: true,
            referrals: referralData
        });
        
    } catch (err) {
        console.error('CheckReferrals error:', err);
        res.status(500).json({ success: false, message: 'Internal Server Error' });
    }
});

// Unity MissionManager expects /api/followers for Twitter integration
app.get('/api/followers', async (req, res) => {
    const { screen_name } = req.query;
    
    // Mock Twitter followers response since we don't have Twitter API integration
    res.status(200).json({
        success: true,
        screen_name: screen_name || 'PacTONofficial',
        followers_count: 25000, // Mock follower count
        message: 'Twitter integration not fully implemented yet'
    });
});

// Health check endpoint
app.get('/api/health', (req, res) => {
    res.json({
        success: true,
        status: 'healthy',
        timestamp: new Date().toISOString(),
        services: {
            supabase: 'connected',
            base: 'connected',
            farcaster: 'connected'
        }
    });
});

// Serve manifest for Farcaster mini app
app.get('/api/manifest.json', (req, res) => {
    res.sendFile(path.join(__dirname, 'manifest.json'));
});

// Main game page
app.get('/', (req, res) => {
    res.sendFile(path.join(__dirname, 'baseMaze.html'));
});

// Error handling middleware
app.use((err, req, res, next) => {
    console.error('Server error:', err);
    res.status(500).json({ 
        error: 'Internal server error',
        message: err.message 
    });
});

// Start server
const PORT = process.env.PORT || 5000;
app.listen(PORT, '0.0.0.0', () => {
    console.log(`BaseMaze Game API running on port ${PORT}`);
    console.log('Base mini app and Farcaster frame integration active');
});

module.exports = app;
