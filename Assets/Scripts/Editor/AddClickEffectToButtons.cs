using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Cong cu Editor: gan ButtonClickEffect cho TAT CA Button trong scene dang mo
/// (ke ca object dang bi tat). Chi gan cho nut chua co script.
///
/// DAT FILE NAY TRONG THU MUC CO TEN "Editor" (vd: Assets/Scripts/Editor/).
/// Dung: menu  Tools > DTU > Add Click Effect To All Buttons (Open Scene)
/// </summary>
public static class AddClickEffectToButtons
{
    [MenuItem("Tools/DTU/Add Click Effect To All Buttons (Open Scene)")]
    private static void Run()
    {
        Button[] buttons = Object.FindObjectsByType<Button>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);

        int added = 0;
        int skipped = 0;

        foreach (Button b in buttons)
        {
            if (b.GetComponent<ButtonClickEffect>() != null)
            {
                skipped++;
                continue;
            }

            Undo.AddComponent<ButtonClickEffect>(b.gameObject);
            EditorSceneManager.MarkSceneDirty(b.gameObject.scene);
            added++;
        }

        Debug.Log("[ButtonClickEffect] Da gan cho " + added + " nut, bo qua " + skipped +
                  " nut da co script. Nho luu scene (Ctrl+S).");
    }
}
