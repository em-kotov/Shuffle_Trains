$ErrorActionPreference = 'Stop'
$pauseRoot = Split-Path $PSScriptRoot
$pauseCode = @"
using ShuffleCats.Audio;
using ShuffleCats.Car.Input;
using ShuffleCats.GameManagers;
using ShuffleCats.Yandex;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
#pragma warning disable 0649
"@ + "`n"
$pauseSources = @(
    'Scripts/Yandex/YandexSdk.cs'
    'Scripts/Yandex/YandexBridge.cs'
    'Scripts/Yandex/YandexLeaderboard.cs'
    'Scripts/Yandex/SaveSnapshot.cs'
    'Scripts/Yandex/CloudSave.cs'
    'Scripts/GameManagers/LocalSave.cs'
    'Scripts/GameManagers/SaveKeys.cs'
    'Scripts/GameManagers/HintSettings.cs'
    'Scripts/GameManagers/LevelProgress.cs'
    'Scripts/Audio/IAudioConsumer.cs'
    'Scripts/Audio/AudioManager.cs'
    'Scripts/Car/ClickDetector/ClickDetector.cs'
)
foreach ($pauseSource in $pauseSources) {
    $pauseText = Get-Content -Raw -LiteralPath (Join-Path $pauseRoot $pauseSource)
    $pauseCode += [regex]::Replace($pauseText, '(?m)^using [^;]+;\r?\n', '') + "`n"
}
$pauseCode += Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot 'YandexPauseRegression.cs.txt')
Add-Type -TypeDefinition $pauseCode
[YandexPauseRegression]::Run()
Write-Output ("PASS: $([YandexPauseRegression]::Passed) assertions against production pause/audio/input code " +
    "(Unity engine APIs stubbed).")
