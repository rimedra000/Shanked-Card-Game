using System;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] private Button playButton;
    [SerializeField] private Button hostButton;
    [SerializeField] private TMP_InputField urlField;
    [SerializeField] private TMP_InputField nameField;

    private void Awake()
    {
        urlField.text=ClientConfig.ConnectionUrl.ToString();
        nameField.text=ClientConfig.username;
        #if !SERVER
        hostButton.gameObject.SetActive(false);
        #endif
    }


    public void SetUrl(string url)
    {
        if (Uri.TryCreate(url, UriKind.Absolute, out Uri result) && (result.Scheme == "ws" || result.Scheme == "wss"))
        {
            ClientConfig.ConnectionUrl=result;    
            playButton.interactable=true;
        }
        else
        {
            playButton.interactable=false;
        }
    }

    public void SetName(string name)
    {
        ClientConfig.username=name;
    }


#if SERVER
    public void Host()
    {
        ClientConfig.ConnectionUrl=new("ws://localhost:" + ClientConfig.HostUrl.Port.ToString() + ClientConfig.HostUrl.AbsolutePath);
        SceneManager.LoadScene(2);
    }
#endif

    public void Play()
    {
        SceneManager.LoadScene(1);
    }
}