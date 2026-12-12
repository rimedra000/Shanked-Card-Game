using UnityEngine;
using Unity.Collections;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using System.Collections.Concurrent;
using WebSocketSharp;
using WebSocketSharp.Server;

public class WebSocketServerBehaviour : MonoBehaviour, IServerSender
{
    WebSocketServer wsServer;
    ServerSimulation serverSimulation;
    List<string> idList = new();
    ConcurrentQueue<(byte[],byte)> dataQueue = new();

    bool endGame;

#if CLIENT
    private void Awake()
    {
        SceneManager.LoadScene(1, LoadSceneMode.Additive);
    }

#endif

    private void Start()
    {
        serverSimulation = new(this);
        Debug.Log("Server start.");
        wsServer = new WebSocketServer(ServerConfig.HostUrl.GetLeftPart(System.UriPartial.Authority));
        wsServer.AddWebSocketService<CardGameService>(ServerConfig.HostUrl.AbsolutePath, s => { s.idList = idList; s.serverSimulation = serverSimulation; s.dataQueue= dataQueue;});
        wsServer.Start();
    }


    void OnDestroy()
    {
        wsServer.Stop();
    }

    void Update()
    {
        if(endGame) SceneManager.LoadScene(0);
        serverSimulation.Compute();
        while(dataQueue.TryDequeue(out var result))
            serverSimulation.ReceiveData(new Data(result.Item1), result.Item2);
    }

    public void SendData(Data data, int id)
    {
        // Debug.Log($"sending({data}) to {id}({idList[id]})");
        wsServer.WebSocketServices[ServerConfig.HostUrl.AbsolutePath].Sessions.SendToAsync(data.bytes, idList[id],_=>{});
    }

    public void EndGame()
    {
        endGame=true;

    }
}

class CardGameService : WebSocketBehavior
{
    public IServerSimulator serverSimulation;
    public List<string> idList;
    public ConcurrentQueue<(byte[],byte)> dataQueue;
    private bool simConnected;

    protected override void OnMessage(MessageEventArgs e)
    {;
        if (simConnected)
        {
            dataQueue.Enqueue((e.RawData,(byte)idList.IndexOf(ID)));
        }
        else
        {
            Data? data;
            lock (serverSimulation)
            {
                data = serverSimulation.NewConnection((byte)idList.IndexOf(ID), e.RawData);    
            }
            if (data.HasValue)
            {
                simConnected = true;
                Send(data.Value.bytes);    
            }
            else
            {
                Close();
            }
            
        }
    }
    protected override void OnClose(CloseEventArgs e)
    {
        if (simConnected)
        {
            lock (serverSimulation)
            {
                serverSimulation.PlayerDisconnect((byte)idList.IndexOf(ID));    
            }
            
        }
        lock (idList)
        {
            idList.RemoveSwapBack(ID);
        }
    }

    protected override void OnOpen()
    {
        lock (idList)
        {
            idList.Add(ID);    
        }
    }
}