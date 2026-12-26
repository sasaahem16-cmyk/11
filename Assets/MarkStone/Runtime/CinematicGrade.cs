using UnityEngine;

namespace MarkStone
{
    // Screen colour grading. F8 toggles it for before/after comparison.
    public sealed class CinematicGrade : MonoBehaviour
    {
        static bool on = true;
        CampaignGame game; Camera above; Material material; bool listens;

        // above: a camera drawn after this one. While it is enabled, it does the grading.
        public void Setup(CampaignGame owner, Camera cameraAbove)
        {
            game = owner; above = cameraAbove; listens = cameraAbove == null;
            var shader = Shader.Find("MarkStone/Cinematic");
            if (shader && shader.isSupported) material = new Material(shader);
        }

        void Update() { if (listens && Input.GetKeyDown(KeyCode.F8)) on = !on; }

        void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (!on || !material || (above && above.enabled)) { UnityEngine.Graphics.Blit(source, destination); return; }
            bool low = game.Graphics != null && game.Graphics.Quality == GraphicsQuality.Low;
            material.SetFloat("_Sharpen", low ? 0f : .25f);
            UnityEngine.Graphics.Blit(source, destination, material);
        }

        void OnDestroy() { if (material) Destroy(material); }
    }
}
