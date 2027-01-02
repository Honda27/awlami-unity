using UnityEngine;
using UnityEngine.SceneManagement;
using Awlamy.Net;
using Awlamy.Core;

public class BootManager : MonoBehaviour
{

    private const string USERNAME_SCENE = "UserNameScreen";   // ١-١: كان "UsernameScreen" والملف UserNameScreen.unity — مشهد مش بيتلاقى
    private const string MAINMENU_SCENE = "MainMenu";

    private const string USERNAME_KEY = "PlayerUsername";

    void Start()
    {
        // 2027-01-02 (أمر المالك: «اللعبة بتفتح عادي مش لازم حساب»):
        // الإقلاع بيروح على MainMenu مباشرة. شاشة الاسم فضلت في المشاهد والكود،
        // بس مش بتتحمّل في الإقلاع — الاسم بيتولد تلقائيًا لو مش موجود.
        string name = PlayerPrefs.GetString(USERNAME_KEY, "");
        if (string.IsNullOrEmpty(name))
        {
            name = "Player" + Random.Range(1000, 9999);
            PlayerPrefs.SetString(USERNAME_KEY, name);
            PlayerPrefs.Save();
        }
        NetBridge.NickName = name;
        if (GameManager.Instance != null) GameManager.Instance.LocalPlayerName = name;
<<<<<<< HEAD
        Mark.Line("BOOT no_account_required name=" + name + " next=" + MAINMENU_SCENE);
=======
        Mark.I("BOOT no_account_required name=" + name + " next=" + MAINMENU_SCENE);
>>>>>>> feat/ui-rule-landscape

        SceneManager.LoadScene(MAINMENU_SCENE);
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