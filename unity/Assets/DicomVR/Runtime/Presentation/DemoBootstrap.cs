using UnityEngine;

namespace DicomVR.Unity.Presentation
{
    /// <summary>
    /// Makes the Sprint 1 demo work in any scene: if no <see cref="StudyLoaderBehaviour"/> exists after the
    /// scene loads, one is created. Avoids versioning a hand-made scene file before the team agrees on one.
    /// </summary>
    public static class DemoBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureLoader()
        {
            if (Object.FindAnyObjectByType<StudyLoaderBehaviour>() == null)
            {
                new GameObject("DicomVR Study Loader").AddComponent<StudyLoaderBehaviour>();
            }
        }
    }
}
