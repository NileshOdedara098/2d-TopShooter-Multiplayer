**Top-Down 2D Shooter with Photon Fusion**

![Untitledvideo-MadewithClipchamp-ezgif com-video-to-gif-converter](https://github.com/user-attachments/assets/b4bae0ef-a1cb-40c1-afd8-4fc4b97dcf09)

Overview

This project is a multiplayer top-down 2D shooter built using Photon Fusion. The game features networked player movement, shooting mechanics, health systems, scoring, and player respawning with full network synchronization.
Key Features Implemented
1. Player Controller System

    Networked Movement: Smooth player movement with collision detection

    Rotation System: Players rotate to face their aim direction

    Shooting Mechanics:

        Networked bullet spawning

        Fire rate cooldown

        Bullet ownership tracking

    Health System:

        Damage taking with visual feedback

        Death/respawn mechanics

        Grace period to prevent self-damage

2. Bullet System

    Physics & Collision:

        Server-authoritative collision handling

        Self-hit prevention grace period

    Visual Effects:

        Hit effects on impact

        Automatic despawn after lifetime

    Damage Application:

        Server-side damage calculation

        Attacker reference tracking for scoring

3. UI Systems

    Health Bars:

        Network-synchronized health display

        Color gradients based on health percentage

        Automatic positioning above players

    Player Labels:

        Username display with score tracking

        Automatic updating of score values

        Position tracking relative to players

4. Networking Infrastructure

    Input Handling:

        Custom input pooling system

        Mouse-to-world direction conversion

    Network Synchronization:

        Networked properties for health, score, and timers

        RPCs for damage application and UI updates

    Player Spawning:

        Random spawn point selection

        Initialization of player-associated objects

5. Game Flow Systems

    Respawn Mechanism:

        Configurable respawn timer

        Random spawn position selection

    Scoring System:

        Kill attribution to attackers

        Network-synchronized score tracking

    Death Effects:

        Visual death indicators

        Automatic cleanup of effect objects

Key Scripts Overview
1. TopDown2DPlayerController.cs

    Handles all player-related logic:

        Movement and rotation

        Shooting and bullet spawning

        Health management and damage taking

        Respawn mechanics

        Score tracking

    Manages associated UI elements (health bar, username label)

2. BulletController.cs

    Controls bullet behavior:

        Movement physics

        Collision detection

        Damage application

        Visual effects

        Automatic despawn

3. PlayerHealthBar.cs

    Network-synchronized health display:

        Tracks associated player

        Updates position relative to player

        Changes color based on health percentage

        Handles player death visibility

4. PlayerUsernameLabel_New.cs

    Displays player information:

        Username and current score

        Position tracking above player

        Automatic score updates

        Handles death state visibility

5. PlayerInputPool.cs

    Input handling system:

        Converts raw input to network data

        Handles movement and aiming

        Manages fire button state

        Network callback implementation

6. DespawnAfterTime.cs

    Utility for automatic object cleanup:

        Simple lifetime management

        Server-authoritative despawn

Network Synchronization Highlights

    Ownership Tracking:

        Bullets track their owner to prevent self-damage

        Damage attribution for proper scoring

    Networked Properties:

        Health, score, and timer states synchronized

        Player alive/dead states maintained across network

    RPC Usage:

        RPC_TakeDamage for applying damage

        RPC_Initialize for UI element setup

        RPC_SetUsernameLabel for name synchronization

    Input Handling:

        Custom input structure (NetworkInputData)

        Mouse position converted to world direction

        Button state tracking with NetworkButtons

Setup & Execution Flow

    Player Spawn:

        Network object initialized

        Health and score reset

        UI elements created (health bar, username label)

    Gameplay Loop:

        Input processed and applied to movement

        Shooting with cooldown enforcement

        Bullet physics and collision detection

        Health updates and damage feedback

    Death/Respawn:

        Death effect spawned

        Respawn timer started

        Player hidden during respawn period

        Random respawn position selected

    Cleanup:

        Bullets auto-despawn after lifetime

        Effects despawn after duration

        UI elements track player positions
