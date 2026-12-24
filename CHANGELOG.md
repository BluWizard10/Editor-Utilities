# [0.4.2]
- Added a fix to an annoying Unity bug (THAT UNITY WON'T FIX) that causes a value of 1,000+ points to throw when dragging off the edge of the screen (Windows Only). [Issue UUM-76890](https://issuetracker.unity.com/issues/15418/changing-the-value-in-ui-builder-by-dragging-increases-it-by-a-few-thousand-points-when-reaching-the-borders-of-the-screen).

# [0.4.1]
- Fixed compiler error in Unity 2022. Whoops!

# [0.4.0]
- Added Animator Pane Width Fix, making the Animator window remember the width of the Layers/Parameters panel again in Unity 6 instead of resetting itself to a narrow 153px every time it opens.

# [0.3.0]
- Added TMPAutoImporter helper (moved over from net.bluwizard.source).
- Updated Namespaces.

# [0.2.0]
- Added a Local Audio Player that hooks to Audio Link, used solely for testing from local audio files (instead of streaming them from the web).
- Added Muscle Limit Copier, to make it somewhat easier for myself to copy Muscle values from one FBX to another.

# [0.1.4]
- Fixed Workflow Dispatch to exclude .git directories.

# [0.1.2]
- Find Alpha Animating Clips: Scans the project to find animation clips that is causing this VRChat bug: https://feedback.vrchat.com/avatar-30/p/fallback-shader-type-hidden-becomes-visible-when-animated-material-alpha-changes

# [0.1.1]
- Find Emission Animations: Created to help a friend find Animation Clips that are interfering with their Emission properties on Poiyomi materials when they were not supposed to (even though they weren't tagged!)

# [0.1.0]
- Initial Commit.
- Added CurveEditorFix, which fixes the annoying resizing issue on the Curve Editor.