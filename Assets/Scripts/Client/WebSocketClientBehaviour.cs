#if UNITY_WEBGL && !UNITY_EDITOR
#define WEB
#endif
#if !WEB
// #define DELAY_DATA
using UnityEngine;
using System;
using System.Collections.Concurrent;
using WebSocketSharp;


public class WebSocketClientBehaviour : MonoBehaviour
{
    public static WebSocketClientBehaviour instance;

    WebSocket wsClient;

    public event EventHandler<Data> onDataReceived;

    ConcurrentQueue<Data> dataQueue = new();

    bool serverDisconnect;

    private void Awake()
    {
        instance = this;
    }

    private void Start()
    {
        Debug.Log("client start");
        wsClient = new(ClientConfig.ConnectionUrl.ToString());
        wsClient.OnMessage += (_, e) => { dataQueue.Enqueue(new Data(e.RawData)); };
        wsClient.OnClose += (_, _) => { serverDisconnect = true; };
        wsClient.OnOpen += (_, _) =>
        {
            byte[] bytes = new byte[ProtocolInfo.magicBytes.Length + System.Text.Encoding.UTF8.GetByteCount(ClientConfig.username)];
            ProtocolInfo.magicBytes.CopyTo(bytes, 0);
            System.Text.Encoding.UTF8.GetBytes(ClientConfig.username).CopyTo(bytes, ProtocolInfo.magicBytes.Length);
            wsClient.Send(bytes);
        };
        wsClient.Connect();
    }

    void OnDestroy()
    {
        wsClient.Close();
    }

    void Update()
    {
        if (serverDisconnect) UnityEngine.SceneManagement.SceneManager.LoadScene(0);
        while (dataQueue.TryDequeue(out Data data))
        {
#if DELAY_DATA
            StartCoroutine(nameof(DelayData),data);
#else
            onDataReceived.Invoke(this, data);
#endif
        }
    }
#if DELAY_DATA
    private static readonly WaitForSeconds _waitForSeconds1 = new(1);
    System.Collections.IEnumerator DelayData(Data data)
    {
        yield return _waitForSeconds1;
        onDataReceived.Invoke(this, data);
    }
#endif

    public void sendData(Data data)
    {
        wsClient.SendAsync(data.bytes, _ => { });
    }
}

#else
using UnityEngine;
using System;
using System.Runtime.InteropServices;
using AOT;

public class WebSocketClientBehaviour : MonoBehaviour
{
    public static WebSocketClientBehaviour instance;
    public event EventHandler<Data> onDataReceived;

    [DllImport("__Internal")]
    private static extern void OpenWebSocket(string str, Action<byte[], int> messageCallback, Action openCallback, Action closeCallback);

    [DllImport("__Internal")]
    private static extern void CloseWebSocket();

    [DllImport("__Internal")]
    private static extern void WebSocketSend(byte[] array, int size);

    void Start()
    {
        OpenWebSocket(ClientConfig.ConnectionUrl.ToString(), JSMessageCallBack, JSOpenCallback, JSCloseCallback);
    }

    void OnDestroy()
    {
        CloseWebSocket();
    }


    private void Awake()
    {
        instance = this;
    }
    [MonoPInvokeCallback(typeof(Action<byte[], int>))]
    public static void JSMessageCallBack([MarshalAs(UnmanagedType.LPArray, ArraySubType = UnmanagedType.U1, SizeParamIndex = 1)] byte[] bytes, int bytesLength)
    {
        // Debug.Log(str);
        instance.onDataReceived.Invoke(instance, new Data(bytes));
    }
    [MonoPInvokeCallback(typeof(Action))]
    public static void JSOpenCallback()
    {
        byte[] bytes = new byte[ProtocolInfo.magicBytes.Length + System.Text.Encoding.UTF8.GetByteCount(ClientConfig.username)];
        ProtocolInfo.magicBytes.CopyTo(bytes,0);
        System.Text.Encoding.UTF8.GetBytes(ClientConfig.username).CopyTo(bytes,ProtocolInfo.magicBytes.Length);
        WebSocketSend(bytes, bytes.Length);
    }

    [MonoPInvokeCallback(typeof(Action))]
    public static void JSCloseCallback()
    {
        UnityEngine.SceneManagement.SceneManager.LoadScene(0);
    }

    public void sendData(Data data)
    {
        WebSocketSend(data.bytes, data.bytes.Length);
        // wsClient.Send(data.bytes);
    }
}
#endif