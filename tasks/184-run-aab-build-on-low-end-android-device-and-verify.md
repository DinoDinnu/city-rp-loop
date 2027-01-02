# Task 184: Run AAB Build on Low-End Android Device and Verify

## Objective
Build the project as an Android App Bundle (AAB) and verify it installs and runs on a low-end Android device (API 21+, 1GB RAM).

## Steps
1. Configure Unity Build Settings for Android (AAB, IL2CPP, ARM64).
2. Run headless build via command line.
3. Deploy to connected low-end device via adb.
4. Launch app and verify no crashes within 30 seconds.
5. Collect logcat for errors.

## Acceptance Criteria
- AAB generated at `Builds/Android/game.aab`.
- `adb install` succeeds.
- App launches and reaches main menu without crash.
- No `AndroidRuntime` fatal errors in logcat.

## Notes
- Requires physical device or emulator with API 21+ and 1GB RAM.
- Use `Unity -batchmode -executeMethod BuildScript.BuildAAB`.
- This task is a follow-up verification step.
