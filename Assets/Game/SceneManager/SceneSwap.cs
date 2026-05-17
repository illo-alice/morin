using UnityEngine;
using Cysharp.Threading.Tasks;
using UnityEngine.SceneManagement;

public class SceneSwap
{
    public static async UniTask LoadSceneAsync(string sceneName, LoadSceneMode mode)
    {
        await SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
    }
    
    public static async UniTask UnloadSceneAsync(string sceneName)
    {
        await SceneManager.UnloadSceneAsync(sceneName);
    }
}
