using System;
using System.IO;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GTP.EditorTools
{
    /// <summary>
    /// Capturas de revisión de las escenas desde la cámara de juego (sin entrar a Play), para revisar el diseño
    /// después de regenerar. Menú: GTP > Capturas de vista previa, o por línea de comandos:
    /// Unity.exe -batchmode -projectPath "Game/GTP Qro" -executeMethod GTP.EditorTools.VistaPrevia.CaptureBatch -vistaOut C:\carpeta
    /// </summary>
    public static class VistaPrevia
    {
        private static readonly Vector3 Offset = new Vector3(0f, 14f, -10f);

        private static readonly (string scene, string name, Vector3 target)[] Shots =
        {
            (SceneNames.Cuarto, "cuarto_cama", new Vector3(-1.5f, 1f, 0.5f)),
            (SceneNames.Cuarto, "cuarto_escritorio", new Vector3(3f, 1f, 1.5f)),
            (SceneNames.Barrio, "barrio_inicio", new Vector3(4f, 1f, 0f)),
            (SceneNames.Barrio, "barrio_grafiti", new Vector3(18f, 1f, 2f)),
            (SceneNames.Barrio, "barrio_asalto", new Vector3(40f, 1f, 0f)),
            (SceneNames.Barrio, "barrio_sigilo", new Vector3(74f, 1f, 0f)),
            (SceneNames.Barrio, "barrio_farmacia", new Vector3(88f, 1f, 1f)),
            (SceneNames.Barrio, "barrio_punto", new Vector3(110f, 1f, -1f)),
            (SceneNames.Encrucijada, "plaza_sur", new Vector3(0f, 1f, -6f)),
            (SceneNames.Encrucijada, "plaza_norte", new Vector3(-4f, 1f, 5f)),
            (SceneNames.RutaBien, "parque_entrada", new Vector3(8f, 1f, 1f)),
            (SceneNames.RutaBien, "parque_mural", new Vector3(32f, 1f, 3f)),
            (SceneNames.RutaMal, "rutamal_bodega", new Vector3(14f, 1f, 0f)),
            (SceneNames.RutaMal, "rutamal_redada", new Vector3(40f, 1f, 0f)),
            (SceneNames.RutaMal, "rutamal_callejon", new Vector3(70f, 1f, 0f)),
            (SceneNames.RutaMal, "rutamal_casa", new Vector3(94f, 1f, 1f)),
            (SceneNames.Spot, "spot", new Vector3(0f, 1f, 4f)),
            (SceneNames.Menu, "menu", Vector3.zero)
        };

        [MenuItem("GTP/Capturas de vista previa")]
        public static void CaptureMenu()
        {
            string dir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "VistaPrevia");
            Capture(dir);
            EditorUtility.RevealInFinder(dir);
        }

        public static void CaptureBatch()
        {
            try
            {
                string[] args = Environment.GetCommandLineArgs();
                int i = Array.IndexOf(args, "-vistaOut");
                string dir = i >= 0 && i + 1 < args.Length ? args[i + 1] : Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "VistaPrevia");
                int only = Array.IndexOf(args, "-vistaSolo");
                Capture(dir, only >= 0 && only + 1 < args.Length ? args[only + 1] : null);
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        public static void Capture(string outDir, string filter = null)
        {
            Directory.CreateDirectory(outDir);
            string openScene = null;
            foreach (var shot in Shots)
            {
                if (!string.IsNullOrEmpty(filter) && !shot.name.Contains(filter) && !shot.scene.Contains(filter)) continue;
                if (openScene != shot.scene)
                {
                    EditorSceneManager.OpenScene("Assets/_Scenes/" + shot.scene + ".unity", OpenSceneMode.Single);
                    openScene = shot.scene;
                    foreach (Transform t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
                        if (t.parent == null && t.name == "Redada") t.gameObject.SetActive(true);
                }

                Camera cam = Camera.main;
                if (cam == null) throw new InvalidOperationException("Sin cámara en " + shot.scene);
                var brain = cam.GetComponent<CinemachineBrain>();
                if (brain != null) brain.enabled = false;
                if (shot.scene != SceneNames.Menu)
                {
                    cam.transform.position = shot.target + Offset;
                    cam.transform.rotation = Quaternion.LookRotation(-Offset, Vector3.up);
                    cam.fieldOfView = 55f;
                }

                const int w = 1600, h = 900;
                var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                cam.targetTexture = rt;
                cam.Render();
                cam.Render(); // la primera pasada inicializa el post-procesado
                RenderTexture.active = rt;
                var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tex.Apply();
                cam.targetTexture = null;
                RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(outDir, shot.name + ".jpg"), tex.EncodeToJPG(85));
                UnityEngine.Object.DestroyImmediate(tex);
                rt.Release();
                UnityEngine.Object.DestroyImmediate(rt);
                Debug.Log("[GTP] Vista previa: " + shot.name);
            }
        }
    }
}
