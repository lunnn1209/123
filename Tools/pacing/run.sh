#!/bin/bash
# 用法：Tools/pacing/run.sh <到第幾章> <場數> [v]   需要 mono，和離線檢查用的 Unity 替身 Stubs.cs（環境變數 STUBS）
cd "$(dirname "$0")"; ROOT=../../Assets/MarsDiner; STUBS=${STUBS:-/home/claude/unity_stubs/Stubs.cs}
python3 make_stubs.py "$STUBS" /tmp/pacing_stubs.cs || exit 1
sed 's/\bDialogueBox\b/DialogueBoxReal/g' $ROOT/Scripts/Story/DialogueBox.cs > /tmp/pacing_dlg.cs
sed 's/\bSfx\b/SfxReal/g' $ROOT/Scripts/Core/Sfx.cs > /tmp/pacing_sfx.cs
mcs -out:/tmp/pacing.exe -main:MarsDiner.Sim -nowarn:0618,0649,0169,0414,0219,0168 -define:ENABLE_INPUT_SYSTEM -define:UNITY_6000_5_OR_NEWER -define:UNITY_EDITOR /tmp/pacing_stubs.cs /tmp/pacing_dlg.cs /tmp/pacing_sfx.cs Shims.cs Sim.cs $(find $ROOT/Scripts -name '*.cs' ! -name DialogueBox.cs ! -name Sfx.cs) 2>&1 | grep -v warning
mono /tmp/pacing.exe "$@"
