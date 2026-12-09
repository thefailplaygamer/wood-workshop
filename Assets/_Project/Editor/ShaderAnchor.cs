using System.IO;
using UnityEditor;
using UnityEngine;

namespace WoodWorkshop.EditorTools
{
    /// <summary>
    /// Writes the one material asset the build needs.
    ///
    /// The world is built from code, so nothing in the build references a shader and Unity
    /// throws them all out. In the editor that goes unnoticed, in a build the workshop comes up
    /// without a single surface. This material exists only to hold the shader in place.
    /// </summary>
    public static class ShaderAnchor
    {
        public const string Path = "Assets/_Project/Resources/lit_vorlage.mat";

        [MenuItem("Wood Workshop/Shader festnageln")]
        public static void Write()
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");

            if (shader == null)
            {
                Debug.LogError("[Anker] Der URP-Shader ist nicht da");
                return;
            }

            Directory.CreateDirectory("Assets/_Project/Resources");

            var found = AssetDatabase.LoadAssetAtPath<Material>(Path);

            if (found != null)
            {
                found.shader = shader;
                EditorUtility.SetDirty(found);
            }
            else
            {
                AssetDatabase.CreateAsset(new Material(shader) { name = "lit_vorlage" }, Path);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[Anker] " + Path);
        }
    }
}
