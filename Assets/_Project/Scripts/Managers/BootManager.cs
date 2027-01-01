using UnityEngine;
using UnityEngine.SceneManagement;
using Awlamy.Net;

public class BootManager : MonoBehaviour
{

    private const string USERNAME_SCENE = "UserNameScreen";   // ١-١: كان "UsernameScreen" والملف UserNameScreen.unity — مشهد مش بيتلاقى
    private const string MAINMENU_SCENE = "MainMenu";

    private const string USERNAME_KEY = "PlayerUsername";

    void Start()
    {
        

        SceneManager.LoadScene(USERNAME_SCENE);
    }


    public static void SaveUsername(string username)
    {
        PlayerPrefs.SetString(USERNAME_KEY, username);
        PlayerPrefs.Save();
        GameManager.Instance.LocalPlayerName = username;
        // LocalPlayerId مش من الاسم — الهوية الشبكية netId وبتتحط لما اللاعب بيتولّد
        // (PlayerStateMachine.OnStartLocalPlayer). الاسم للعرض واللوج بس.

        
        NetBridge.NickName = username;
        

        
    }
}