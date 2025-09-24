# Overview

Bazemaze is a Unity WebGL-based maze game with blockchain integration on the Base network and social features through Farcaster. Players earn PCTN tokens for gameplay achievements and can participate in leaderboards. The application serves as both a traditional web game and a Farcaster Frame, enabling social sharing and viral distribution through the Farcaster protocol.

## Current Setup Status (Sept 24, 2025)

✅ **Successfully Imported to Replit Environment**
- Express.js server configured and running on port 5000 (0.0.0.0 host)
- All npm dependencies installed and working
- CORS properly configured for Replit proxy/iframe setup with allowedOrigins including Replit domains
- Workflow configured for continuous server operation
- Deployment settings configured for autoscale production deployment
- Replit domain URLs updated in Farcaster frame integration

⚠️ **Missing Components**
- Unity WebGL build files (Build/ directory not present in repository)
- Environment variables for full functionality (Supabase database access)

🔧 **Working Features**
- Backend API endpoints (/api/health, /api/base/status, etc.) - ✅ Tested and working
- Farcaster Frame integration (/api/frame) with correct Replit URLs - ✅ Tested and working  
- Base blockchain connectivity and status checking - ✅ Connected to Base Mainnet
- Static file serving with proper cache control for development
- Error handling for missing environment variables (graceful degradation)
- Server properly bound to 0.0.0.0:5000 for Replit environment

# User Preferences

Preferred communication style: Simple, everyday language.

# System Architecture

## Backend Architecture
- **Express.js Server**: Main API server handling all endpoints and middleware
- **Modular Route Structure**: Separate route modules for frame handling, Base blockchain integration, mini-app functionality, and wallet authentication
- **Serverless Deployment**: Configured for Vercel with serverless-http wrapper for production scaling

## Frontend Architecture  
- **Unity WebGL Game**: Core game engine served as static files with progress loading system
- **Farcaster Frame Integration**: Custom frame responses for social media integration within the Farcaster ecosystem
- **Static File Serving**: Express serves Unity build files and public assets with cache control headers

## Authentication Systems
- **Farcaster Authentication**: Supports Farcaster users via FID (Farcaster ID) verification through the Farcaster Hub API
- **Base Wallet Authentication**: Secure wallet verification using cryptographic signatures and temporary nonces
- **Social Login Integration**: Seamless authentication through the Farcaster social platform

## Game Economy & Blockchain Integration
- **Base Network Integration**: Built on Base L2 for lower transaction costs and faster confirmations
- **PCTN Token Rewards**: Custom ERC-20 token distribution for gameplay achievements and milestones
- **Wallet Connection**: Users can connect Base-compatible wallets to claim earned tokens
- **Game Treasury System**: Centralized treasury wallet manages token distribution and game economics

## Data Management
- **Real-time Leaderboards**: Live ranking system based on player performance and token balances
- **Player Progress Tracking**: Persistent storage of game achievements, scores, and earned rewards
- **Social Features**: Referral system and social sharing capabilities integrated with Farcaster

# External Dependencies

## Database & Storage
- **Supabase**: PostgreSQL database service for user data, game scores, authentication nonces, and leaderboard management

## Blockchain Infrastructure  
- **Viem**: Ethereum client library for Base network interactions and smart contract communication
- **Base Mainnet**: Layer 2 blockchain for PCTN token transactions and wallet operations

## Social Platform Integrations
- **Farcaster Hub API**: For user verification, cast retrieval, and frame signature validation via Neynar API
- **Farcaster Frames**: Native integration for social sharing and viral distribution within the Farcaster ecosystem

## Development & Deployment
- **Vercel**: Serverless hosting platform with automatic deployments and edge network distribution
- **Unity WebGL**: Game engine for browser-based gameplay with compressed asset delivery
- **Express.js Ecosystem**: Core server framework with CORS, body parsing, compression, and static file serving capabilities