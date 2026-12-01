using UnityEngine;
using UnityEngine.SceneManagement;

namespace HrustVectorDemo
{
    public sealed class DemoMenu : MonoBehaviour
    {
        public void PlayShift()
        {
            SceneManager.LoadScene("hrust babaya");
        }

        public void ExitGame()
        {
            UnityEngine.Application.Quit();
        }
    }
}