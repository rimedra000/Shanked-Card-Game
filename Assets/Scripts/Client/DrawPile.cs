using TMPro;
using UnityEngine;

public class DrawPile : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created

    public int cardsRemaining = 108;
    [SerializeField] private GameObject cardPrefab;
    [SerializeField] private Transform cardsParent;
    [SerializeField] private TMP_Text remainingCardsText;

    private void Start()
    {
        WebSocketClientBehaviour.instance.onDataReceived += ReceiveData;
        for (int i = 0; i < 108; i++)
        {
            Instantiate(cardPrefab, cardsParent);
        }
    }

    private void ReceiveData(object sender, Data data)
    {
        if (!data.isGameEventData()) return;
        GameEventData gameEventData = data.GetGameEventData();
        GameEvent gameEvent = gameEventData.gameEvent;
        if (gameEvent != GameEvent.DrawCards &&
            gameEvent != GameEvent.DealHandCards &&
            gameEvent != GameEvent.DealHiddenCards &&
            gameEvent != GameEvent.DealShownCards)
        {
            return;
        }

        cardsRemaining -= gameEventData.cards.Length;
        remainingCardsText.SetText("{0}", cardsRemaining);
        if (cardsRemaining == 0) remainingCardsText.SetText("");
        for (int i = cardsParent.childCount - 1; i >= cardsRemaining; i--)
        {
            Destroy(cardsParent.GetChild(i).gameObject);
        }
    }

}