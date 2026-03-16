# SceneTransitionManager Setup Guide

## Problem
SceneTransitionManager disappears from hierarchy when game starts.

## Solution - Complete Setup

### Step 1: Create SceneTransitionManager GameObject in MapScene

In your **MapScene**:
1. Create an empty GameObject at **root level** (NOT as a child of anything)
   - Name: `SceneTransitionManager`
   - Position: (0, 0, 0)
   
2. Attach the `SceneTransitionManager` script to it

3. **IMPORTANT**: Leave the `fadeImage` field EMPTY for now (we'll assign the Canvas next)

### Step 2: Create Fade UI Canvas

1. Create a new **Canvas** in the scene
   - Right-click → UI → Canvas
   - Name it: `FadeCanvas`
   - **Set Canvas to Screen Space - Overlay** (not Camera)
   - Canvas Scaler: Keep default
   - **Sort Order: 999** (so it renders on top)

2. Create an **Image** child under FadeCanvas
   - Right-click FadeCanvas → UI → Image
   - Name it: `FadePanel`
   - 
3. Configure FadePanel Image component:
   - **Anchor Presets**: Stretch → Full Screen (click with Alt held)
   - **Color**: Black (0, 0, 0)
   - **Alpha**: 0 (fully transparent)

4. Back in inspector, select **SceneTransitionManager**
   - Drag **FadePanel** Image into the `fadeImage` field

### Step 3: Configure Scene Names

In SceneTransitionManager inspector, check:
- `mapSceneName` = "MapScene" (exact match with scene name in Build Settings)
- `combatSceneName` = "CombatScene" (exact match with scene name in Build Settings)

### Step 4: Verify Build Settings

1. Open **File → Build Settings**
2. Add scenes in this order:
   - Index 0: MapScene
   - Index 1: CombatScene
3. **Save**

### Step 5: Test

Run the game:
- You should see `[SceneTransitionManager.Awake] Instance created and set to DontDestroyOnLoad` in console
- The GameObject should stay in hierarchy (not disappear)
- Hierarchy should show `SceneTransitionManager` with `FadeCanvas` as child

---

## If It Still Disappears

Check these in order:

1. **Is FadePanel Image set?**
   - If `fadeImage` is null, you'll see error: `[SceneTransitionManager] fadeImage is NULL!`
   - Assign the FadePanel Image

2. **Is there another SceneTransitionManager script somewhere?**
   - Search workspace for other SceneTransitionManager scripts
   - Delete extras or disable duplicate GameObjects

3. **Is SceneTransitionManager a child of something?**
   - It MUST be at root level of scene
   - Don't put it under Canvas or any other parent

4. **Check the console log** when you start the game:
   - If you see `[SceneTransitionManager] Instance already exists! Destroying duplicate` 
   - Then you have multiple instances (see point 2)

---

## Complete Parry→Combat Flow

After setup above, when parry completes:

```
[Timeline] OnTimelineStopped called
[Timeline] Encounter done: ParrySuccess
[Timeline] Firing OnEncounterComplete event  
[Timeline] Triggering scene transition as backup
[Bridge.ForceStartCombat] Called with outcome: ParrySuccess
[Bridge] Calling GoToCombat()
[SceneTransitionManager] GoToCombat called. combatSceneName='CombatScene'
[SceneTransitionManager] TransitionTo coroutine started for scene: CombatScene
[SceneTransitionManager] Fade out complete, loading scene: CombatScene
[SceneTransitionManager] Scene loaded, fading in
[SceneTransitionManager] Fade in complete
```

If any of these logs are missing, the flow is broken at that point.
