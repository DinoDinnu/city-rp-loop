# 144 - Verify AdMob plugin and AndroidManifest setup

## Goal
Confirm Google Mobile Ads Unity plugin is imported and AndroidManifest.xml contains com.google.android.gms.ads.APPLICATION_ID metadata.

## Acceptance Test
Build passes; AndroidManifest.xml verified to have APPLICATION_ID meta-data; AdManager.cs compiles without missing namespace errors.

## Size / Performance Limit
No size increase; verification only.

## Files Likely to Change
- `game/Assets/Plugins/Android/AndroidManifest.xml`
- `game/Assets/Scripts/Ads/AdManager.cs`
