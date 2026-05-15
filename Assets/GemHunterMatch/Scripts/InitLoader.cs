using UnityEngine;
using UnityEngine.SceneManagement;

namespace Match3
{
    public class InitLoader : MonoBehaviour
    {
        [SerializeField] private string startupSceneName = "2Dprocedural";

        private void Awake()
        {
            SceneManager.LoadScene(startupSceneName, LoadSceneMode.Single);
        }
    }
}
