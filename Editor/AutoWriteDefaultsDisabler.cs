using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Mitsuki.AnimatorTools
{
    /// <summary>
    /// Animatorウィンドウで新しく追加されたステートのWrite Defaultsを自動的にオフにする拡張機能です。
    /// （VRChatにおける推奨設定に自動であわせることを目的としています。）
    /// </summary>
    [InitializeOnLoad]
    public static class AutoWriteDefaultsDisabler
    {
        private const string PreffKey = "Mitsuki_AutoDisableWriteDefaults";
        private static bool isEnabled = true;

        static AutoWriteDefaultsDisabler()
        {
            // プリファレンスから保存された設定を読み込みます
            isEnabled = EditorPrefs.GetBool(PreffKey, true);
            
            // Unity 2021.2以降で利用可能な新しいアセット変更イベントに登録します
#if UNITY_2021_2_OR_NEWER
            ObjectChangeEvents.changesPublished += OnChangesPublished;
#endif
        }

        [SettingsProvider]
        public static SettingsProvider CreateSettingsProvider()
        {
            var provider = new SettingsProvider("Preferences/Mitsuki/Animator Settings", SettingsScope.User)
            {
                label = "Animator Settings",
                guiHandler = (searchContext) =>
                {
                    EditorGUI.BeginChangeCheck();
                    
                    EditorGUILayout.LabelField("Auto Write Defaults Disabler", EditorStyles.boldLabel);
                    EditorGUILayout.HelpBox(
                        "Animatorウィンドウで新しく追加されたステート(State)の「Write Defaults」を自動的にオフにします。\n" +
                        "※VRChatなどで推奨される設定に合わせるための機能です。", 
                        MessageType.Info);
                    
                    EditorGUILayout.Space();
                    
                    isEnabled = EditorGUILayout.ToggleLeft("新しいステートの Write Defaults を自動でオフにする", isEnabled);
                    
                    if (EditorGUI.EndChangeCheck())
                    {
                        EditorPrefs.SetBool(PreffKey, isEnabled);
                    }
                }
            };
            return provider;
        }

#if UNITY_2021_2_OR_NEWER
        private static void OnChangesPublished(ref ObjectChangeEventStream stream)
        {
            if (!isEnabled) return;

            for (int i = 0; i < stream.length; ++i)
            {
                // 新しいアセットまたはサブアセット（AnimatorStateなど）が作成されたかをチェック
                if (stream.GetEventType(i) == ObjectChangeKind.CreateAssetObject)
                {
                    stream.GetCreateAssetObjectEvent(i, out var createEvent);
                    var obj = EditorUtility.InstanceIDToObject(createEvent.instanceId);
                    
                    // 新しく作られたオブジェクトがAnimatorStateで、かつWriteDefaultsがオンになっている場合
                    if (obj is AnimatorState state && state.writeDefaultValues)
                    {
                        DisableWriteDefaults(state);
                    }
                }
            }
        }
#endif

        private static void DisableWriteDefaults(AnimatorState state)
        {
            if (state == null || !state.writeDefaultValues) return;
            
            // Undoシステムに登録し、Ctrl+Zで元に戻せるようにします
            Undo.RecordObject(state, "Auto Disable Write Defaults");
            state.writeDefaultValues = false;
        }
    }
}
