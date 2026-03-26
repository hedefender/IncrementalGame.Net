# Incremental Game: Development History & Technical Reference

This document serves as a comprehensive reference for the changes, architectural decisions, and features implemented during the translation and expansion of the Incremental Game from Java to C#/.NET.

---

## 🏗️ Phase 1: Core System & Achievement Integration
*Source: Session edebe90a-5856-49b6-be95-253ae5d82d6f*

### 1. Achievement System
- **Seeding**: Automatically seeds 30 achievements and 50 buffs from CSV.
- **Logic**: Multipliers apply immediately upon reaching milestones (milestones linked to business ownership).
- **UI**: Dedicated Achievements tab with progress bars and "Affirm" functionality.

### 2. Revenue Intelligence Dashboard
- **SQL Backend**: Powered by the `v_Revenue_Breakdown` view.
- **Breakdown**: Separates local (upgrade/achievement) vs global bonuses.
- **Math Integration**: Syncs C# math with SQL VIEW logic for accuracy.

### 3. Bulk Purchase System
- **Scaling**: Geometric progression costs for `x1`, `x10`, `x100`.
- **Max Buy**: Logarithmic calculation to determine maximum affordable units instantly.

---

## 🚀 Phase 2: Migration, Expansion & Testing Tools
*Source: Session 367bf93c-d04d-4a73-b8a1-918186bf46ef*

### 1. Repository Migration
- **Decoupling**: Moved the C# project (`IncrementalGame.Net`) from the mixed Java repository into its own dedicated Git repository.
- **Git Hygiene**: Implemented a standard .NET `.gitignore` excluding build artifacts and shortcuts.

### 2. Massive Content Expansion
- **Milestones**: Expanded upgrades from level 300 up to **level 1000** for all 10 businesses.
- **Quantity**: 280+ new thematic upgrades added to `upgrades.csv`.
- **Naming Themes**: Used futuristic/technical prefixes: *Quantum*, *Neural*, *Atomic*, *Reality-Warping*, *Sentient*, etc.

### 3. Grind & Balance Tuning
- **Multipliers**: Adjusted to 1.5x (every 25 units) and 2.0x (every 100 units).
- **Impact**: Creates a more consistent, "grindier" progression feel suitable for long-term play.

### 4. Admin/Developer Tools
- **🧪 Test Multiplier**: Added a global engine switch (x1, x10, x100) to speed up testing of high-tier content.

---

## 🛠️ Technical Stack Summary
- **Language**: C# 10 / .NET 6+
- **Framework**: WPF (Windows Presentation Foundation)
- **Database**: SQLite with Entity Framework Core (EF Core)
- **Architecture**: Data-driven (CSV seeding) with a central `GameEngine` and specific `BusinessLogic` wrappers.

---

*Verified Build Status: 0 Errors*
*Last Updated: 2026-03-20*
