# Encounter → Combat Transition Setup Guide

## Overview

This system handles the flow when a player touches an enemy on the map:
1. **Timeline Encounter** plays (parry mini-game)
2. Player completes parries (success/miss)
3. **Scene transitions** to Combat scene with result data

---

## Prerequisites

- MapScene (your main map)
- CombatScene (your combat game)
- Enemy prefab or instance on the map
- Timeline playable with parry signals

---

## Setup Steps

### Step 1: Scene Manager Setup

Create a **SceneTransitionManager** in your MapScene (only once per project):

#### 1a. Create GameObject

1. In **MapScene**, right-click in Hierarchy → Create empty GameObject
2. Name it: `SceneTransitionManager`
3. Position: (0, 0, 0)
4. **Important**: Must be at ROOT level (not nested under anything)

#### 1b. Attach Script

1. Select the GameObject
2. Add Component → Search "SceneTransitionManager"
3. Attach the script

#### 1c. Create Canvas UI

1. Right-click in Hierarchy → UI → Canvas
2. Name it: `FadeCanvas`
3. In Canvas inspector:
   - Canvas: **Screen Space - Overlay** (not Camera)
   - Sort Order: **999**

#### 1d. Create FadePanel Image

1. Right-click FadeCanvas → UI → Image
2. Name it: `FadePanel`
3. In Image component:
   - Anchor Presets: **Stretch** (with Alt held) → make full screen
   - Color: **Black** (0, 0, 0, 1)
   - Alpha: **0** (fully transparent)

#### 1e. Assign References

1. Select **SceneTransitionManager** GameObject
2. In inspector, drag **FadePanel** (the Image) into the `fadeImage` field
3. Verify:
   - `mapSceneName` = "MapScene" (exact scene name)
   - `combatSceneName` = "CombatScene" (exact scene name)

---

### Step 2: Enemy Setup

Your MapEnemy must have these components:

#### 2a. MapEnemy Components

On the **MapEnemy** GameObject (root), add if missing:

1. **MapEnemy** script (already attached)
2. **EncounterTimelineController** script
   - Add Component → Search for script
3. **EncounterSignalReceiver** script
   - Add Component → Search for script
4. **PlayableDirector** component
   - Add Component → Playable Director
5. **BoxCollider2D** (body collision)
   - Is Trigger: ❌ (unchecked)
6. **CircleCollider2D** (trigger zone)
   - Is Trigger: ✅ (checked)
   - Radius: 2-3

#### 2b. Assign Timeline Data

In **EncounterTimelineController** inspector:

1. `director` field → Drag the **PlayableDirector** component
2. `signalReceiver` field → Drag the **EncounterSignalReceiver** component
3. `totalParryCount` → Match your timeline (usually 3)

#### 2c. Assign Enemy Data

In **MapEnemy** inspector:

1. `enemyGroupData` → Drag your EnemyGroupData asset
2. `timelineController` field → Leave EMPTY (auto-discovers)
   - Or manually drag EncounterTimelineController component

#### 2d. Setup Colliders

- **BoxCollider2D** (body):
  - Size: fits your enemy sprite
  - Position: centered on body
  
- **CircleCollider2D** (trigger zone):
  - Radius: 2-3 units (detection range)
  - Position: centered on enemy

---

### Step 3: Combat Bridge

Create **EncounterCombatBridge** (once per map):

1. In MapScene, create empty GameObject
2. Name it: `EncounterCombatBridge`
3. Add Component → Search for script → Attach
4. No fields to assign (it's a singleton and auto-finds things)

---

### Step 4: Build Settings

1. Open **File → Build Settings**
2. Add scenes in this order:
   - Index 0: **MapScene**
   - Index 1: **CombatScene**
3. Click **Save**

---

## Verification Checklist

Run the game. In the Console, should see:

```
✅ [SceneTransitionManager] ✅ Initialized (DontDestroyOnLoad)
✅ [Bridge] ✅ EncounterCombatBridge initialized
```

When you trigger an encounter:

```
✅ [MapEnemy] ✅ timelineController auto-found on same GameObject
✅ [MapEnemy] 🚨 Encounter triggered!
✅ [MapEnemy] Setup ready: X players, Y enemies
✅ [MapEnemy] Starting timeline encounter
✅ [Timeline] ▶ Encounter started
```

After parries complete:

```
✅ [Timeline] ⏹ Director stopped, running=True
✅ [Timeline] 🎯 Result: ParrySuccess (X/3 success)
✅ [Timeline] Calling bridge directly
✅ [Bridge] 🎯 ForceStartCombat received: ParrySuccess
✅ [Bridge] ✓ Combat data saved to carrier
✅ [SceneTransitionManager] 🔴 GoToCombat → CombatScene
✅ [SceneTransitionManager] ⏹ Director stopped, starting transition...
✅ [Scene transitions to CombatScene]
```

---

## Component Reference

### SceneTransitionManager
- **What it does**: Handles fade effects for scene transitions
- **Setup**: MapScene, root level, with fade canvas
- **Singleton**: Yes (only one per project)
- **Persistence**: Yes (DontDestroyOnLoad)

### MapEnemy
- **What it does**: Detects player, triggers encounter, handles result
- **Setup**: On map, with colliders and timeline controller
- **Singleton**: No (multiple enemies possible)

### EncounterTimelineController
- **What it does**: Tracks parry progress, fires completion event
- **Setup**: Same GameObject as MapEnemy
- **Auto-discovery**: Yes (finds director and signalReceiver)

### EncounterSignalReceiver
- **What it does**: Manages parry rounds, pauses/resumes timeline
- **Setup**: Same GameObject as MapEnemy

### EncounterCombatBridge
- **What it does**: Converts encounter result to combat setup, triggers scene transition
- **Setup**: Any GameObject in MapScene (singleton finds it automatically)
- **Auto-discovery**: Yes (finds scenemanager automatically)

---

## Flow Diagram

```
Player touches enemy
    ↓
MapEnemy.OnTriggerEnter2D()
    ├─→ Prepare combat data (players/enemies)
    ├─→ Call Bridge.PrepareEncounter()
    └─→ Call TimelineController.StartEncounter()
            ↓
        EncounterTimelineController.StartEncounter()
            ├─→ Set running = true
            ├─→ Lock player
            └─→ director.Play()
                    ↓
                Timeline plays with parry events
                    ↓
                EncounterSignalReceiver pauses/resumes director
                    ↓
                After all parries, director.Stop()
                    ↓
                EncounterTimelineController.OnDirectorStopped()
                    ├─→ Calculate result
                    ├─→ Fire OnEncounterComplete event (→ MapEnemy)
                    └─→ Call Bridge.ForceStartCombat()
                            ↓
                        EncounterCombatBridge.ForceStartCombat()
                            ├─→ Save data to CombatDataCarrier
                            └─→ SceneTransitionManager.GoToCombat()
                                    ↓
                                SceneTransitionManager.DoTransition()
                                    ├─→ Fade to black
                                    ├─→ Load CombatScene
                                    └─→ Fade back in
```

---

## Common Issues

### Issue: "timelineController is NULL"
**Cause**: EncounterTimelineController not on same GameObject as MapEnemy
**Fix**: Add EncounterTimelineController to the MapEnemy GameObject

### Issue: "No parry UI appears"
**Cause**: EncounterSignalReceiver not assigned or parryRingUI missing
**Fix**: 
1. Add EncounterSignalReceiver to MapEnemy GameObject
2. Assign your parry ring UI prefab to it

### Issue: "Scene doesn't transition"
**Cause**: SceneTransitionManager missing or BuildSettings incorrect
**Fix**:
1. Check SceneTransitionManager exists in MapScene (Hierarchy)
2. Check fadeImage is assigned in inspector
3. Verify "MapScene" and "CombatScene" are in Build Settings exactly

### Issue: "Combat scene loads but has no data"
**Cause**: CombatDataCarrier not receiving data
**Fix**:
1. Check MapEncounterTrigger exists
2. Check BuildPlayerSetupPublic() returns valid data
3. Check CombatSceneInitializer reads from carrier

### Issue: "FadePanel not visible"
**Cause**: Canvas or Image misconfigured
**Fix**:
1. Canvas: Screen Space - **Overlay** (not Camera)
2. Canvas Sort Order: **999** (top layer)
3. Image: Color = Black, Alpha = 0 (initially transparent)

---

## Testing Checklist

- [ ] MapScene opens correctly
- [ ] CombatScene exists in Build Settings
- [ ] SceneTransitionManager visible in Hierarchy (doesn't disappear at startup)
- [ ] Enemy can be triggered (player gets locked)
- [ ] Parry UI appears when encounter starts
- [ ] Parries can be completed (3 rounds)
- [ ] Console shows all ✅ logs
- [ ] Scene fades to black after parries
- [ ] CombatScene loads with fade effect
- [ ] Combat starts with correct player/enemy setup

---

## Debugging Tips

1. **Enable Console Logs**
   - Window → General → Console (in-game)
   - All components log with markers: ✅ ❌ 🎯 ⏹ etc.

2. **Check Hierarchy During Runtime**
   - Is SceneTransitionManager still there after startup?
   - Does it persist across scene loads?

3. **Verify References**
   - Select MapEnemy → Check all fields in Inspector
   - Select SceneTransitionManager → Check fadeImage assigned

4. **Test Scene Transition Manually**
   - In SceneTransitionManager inspector, call GoToCombat() (right-click function)
   - Should fade out/in and load CombatScene

5. **Use SetupValidator Script**
   - Add SetupValidator.cs to any GameObject
   - Run game, check console for validation report

---

## Advanced: Customization

### Change Fade Duration
- SceneTransitionManager → `fadeDuration` (default 0.5s)

### Change Parry Count
- MapEnemy → EncounterTimelineController → `totalParryCount` (default 3)

### Change Stun Behavior
- EncounterCombatBridge → Lines ~65-67 (stun flags based on outcome)

### Add More Enemies
- Duplicate MapEnemy prefab
- Each gets its own Timeline playable

---

## Summary

**Minimum Setup:**
1. ✅ SceneTransitionManager in MapScene (root level + fade canvas)
2. ✅ MapEnemy with components (TimelineController + SignalReceiver + Director)
3. ✅ EncounterCombatBridge in MapScene
4. ✅ MapScene & CombatScene in Build Settings

**Automatic:**
- Singleton patterns find each other
- Components auto-discover on same GameObject
- No manual wiring needed after initial setup

**Test:**
- Touch enemy → Timeline starts
- Complete parries → Scene transitions to Combat
