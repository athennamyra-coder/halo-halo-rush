using System.Collections.Generic;
using System.Linq;
using UnityEngine;

#if UNITY_EDITOR

using UnityEditor;
using UnityEditor.Build;

[InitializeOnLoad]
public class TemplateEditorDetection : Editor {

    static TemplateEditorDetection() {
        var target = NamedBuildTarget.FromBuildTargetGroup(EditorUserBuildSettings.selectedBuildTargetGroup);
        string currentDefineSymbols = PlayerSettings.GetScriptingDefineSymbols(target);
        List<string> allDefineSymbols = currentDefineSymbols.Split(';').Where(s => !string.IsNullOrEmpty(s)).ToList();

        var platformer = System.Type.GetType("Platformer.Core.Simulation", false);
        var kart = System.Type.GetType("KartGame.KartSystems.KartMovement", false);
        var ballgame = System.Type.GetType("TeamBallGame.Simulation", false);

        var platformerDefine = "UNITY_TEMPLATE_PLATFORMER";
        var kartDefine = "UNITY_TEMPLATE_KART";
        var ballgameDefine = "UNITY_TEMPLATE_BALLGAME";

        bool changed = false;
        if (platformer != null && !allDefineSymbols.Contains(platformerDefine)) { allDefineSymbols.Add(platformerDefine); changed = true; }
        if (kart != null && !allDefineSymbols.Contains(kartDefine)) { allDefineSymbols.Add(kartDefine); changed = true; }
        if (ballgame != null && !allDefineSymbols.Contains(ballgameDefine)) { allDefineSymbols.Add(ballgameDefine); changed = true; }

        if (changed) PlayerSettings.SetScriptingDefineSymbols(target, string.Join(";", allDefineSymbols.ToArray()));
    }

}

#endif
