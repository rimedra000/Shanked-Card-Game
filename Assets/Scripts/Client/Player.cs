using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Player : MonoBehaviour
{
    private List<CardObject> handCards = new(3);
    private List<CardObject> hiddenCards = new(3);
    private List<CardObject> shownCards = new(3);

    private List<CardObject> selectedCards = new();

    [SerializeField] private GameObject cardPrefab;
    [SerializeField] private RectTransform handCardsTransform;
    [SerializeField] private RectTransform shownCardsTransform;
    [SerializeField] private RectTransform hiddenCardsTransform;
    [SerializeField] private Button button;
    [SerializeField] private Button pileButton;
    [SerializeField] private Button readyButton;
    [SerializeField] private PlayPile playPile;
    // [SerializeField] private WebSocketClientBehaviour clientBehaviour;
    [SerializeField] private TextMeshProUGUI buttonText;

    private int playerID = -1;
    private bool turn = false;
    private bool isSetup = true;

    private bool isReady = false;
    private bool isShanked;

    private float cardAspectRatio;
    private void Start()
    {
        button.onClick.AddListener(PlayerConfirm);
        readyButton.onClick.AddListener(ReadyConfirm);
        WebSocketClientBehaviour.instance.onDataReceived += ReceiveData;
        cardAspectRatio = cardPrefab.GetComponent<AspectRatioFitter>().aspectRatio;
    }

    private void ReceiveData(object _, Data data)
    {
        if (playerID == -1)
        {
            Init(data);
            return;
        }

        if (data.isGameEventData())
        {
            GameEventData gameEventData = data.GetGameEventData();

            if (gameEventData.gameEvent == GameEvent.StartTurn)
            {

                if (turn && gameEventData.player != playerID)
                {
                    turn = false;    //turn end
                    EndTurn();
                }


                // if(gameEventData.header.player!=playerID)
                // {
                //     //others turns
                // }


                if (isSetup)
                {
                    SetupEnd();
                }
            }

            if (gameEventData.player != playerID) return;
            CardStruct[] cards = gameEventData.cards;
            switch (gameEventData.gameEvent)
            {
                case GameEvent.PlayCards:
                    PlayCards(cards);
                    break;
                case GameEvent.MoveShownCard:
                    MoveShownCard(cards);
                    break;
                case GameEvent.MoveHiddenCard:
                    MoveHiddenCard(cards);
                    break;
                case GameEvent.SwapHand:
                    SwapHand(cards);
                    break;
                case GameEvent.DrawCards:
                    DrawCards(cards);
                    break;
                case GameEvent.StartTurn:
                    StartTurn();
                    break;
                case GameEvent.DealHiddenCards:
                    DealHiddenCards(cards);
                    break;
                case GameEvent.DealShownCards:
                    DealShownCards(cards);
                    break;
                case GameEvent.DealHandCards:
                    DealHandCards(cards);
                    break;
                case GameEvent.SwapCards:
                    SwapCards(cards);
                    break;
                case GameEvent.Shanked:
                    Shanked(cards);
                    break;
            }
        }
        else
        {
            OtherEventData otherEventData = data.GetOtherEventData();
            if (otherEventData.otherEvent == OtherEvent.RemovePlayer && playerID == otherEventData.miscData)
                RemovePlayer();

        }

    }

    private void SetupEnd()
    {
        Destroy(readyButton.gameObject);
        isSetup = false;
        SetCardsInteract(shownCards, false);
        SetCardsInteract(handCards, false);
        button.interactable = false;
        DeSelectAll();
        pileButton.onClick.AddListener(PlayerConfirm);
    }

    private void RemovePlayer()
    {
        for (int i = handCards.Count - 1; i >= 0; i--)
        {
            CardObject item = handCards[i];
            Destroy(item.gameObject);
        }
        for (int i = shownCards.Count - 1; i >= 0; i--)
        {
            CardObject item = shownCards[i];
            Destroy(item.gameObject);
        }
        for (int i = hiddenCards.Count - 1; i >= 0; i--)
        {
            CardObject item = hiddenCards[i];
            Destroy(item.gameObject);
        }
        handCards.Clear();
        shownCards.Clear();
        hiddenCards.Clear();
    }


    private void Init(Data data)
    {
        // Debug.Log(e.dataHeader.player);
        playerID = data.GetOtherEventData().miscData;
        readyButton.interactable = true;

        byte[] name = System.Text.Encoding.UTF8.GetBytes(ClientConfig.username);
        SendData(new OtherEventData((byte)playerID, OtherEvent.AddPlayer, name));
    }

    private void StartTurn()
    {
        turn = true;
        SetInteractablity();
    }

    private void EndTurn()
    {
        buttonText.text = "";
        SetCardsInteract(handCards, false);
        SetCardsInteract(shownCards, false);
        SetCardsInteract(hiddenCards, false);
        button.interactable = false;
    }

    private void SetInteractablity()
    {
        bool emptyHandCards = handCards.Count <= 0;
        bool emptyShownCards = shownCards.Count <= 0;
        bool emptyHiddenCards = hiddenCards.Count <= 0;
        isShanked = false;
        button.interactable = false;

        if (!emptyHandCards)
        {
            buttonText.text = "Play Cards";
            SetCardsInteract(hiddenCards, false);
            SetCardsInteract(shownCards, false);
            isShanked = true;
            foreach (CardObject card in handCards)
            {
                bool isValid = playPile.ValidCard(card.cardStruct.value);
                if (isValid) isShanked = false;
                card.button.interactable = isValid;
            }
            if (isShanked)
            {
                button.interactable = true;
                buttonText.text = "Shanked";
            }
        }
        else if (!emptyShownCards)
        {
            buttonText.text = "Move Cards";
            SetCardsInteract(hiddenCards, false);
            SetCardsInteract(shownCards, true);

        }
        else if (!emptyHiddenCards)
        {
            buttonText.text = "Move Cards";
            SetCardsInteract(hiddenCards, true);
        }
    }

    private void Shanked(CardStruct[] cards)
    {
        CalculateContentWidth(handCards.Count + cards.Length);
        foreach (CardStruct card in cards)
        {
            MakeHandCard(card);
        }

        SortHand();

    }

    private void SwapCards(CardStruct[] cards)
    {
        DeSelectAll();
        RemoveCard(cards[0], shownCards);
        shownCards.Add(MakeCard(cards[1], shownCardsTransform));
        RemoveCard(cards[1], handCards);
        handCards.Add(MakeCard(cards[0], handCardsTransform));
        SetCardsInteract(handCards, true);
        SetCardsInteract(shownCards, true);
        button.interactable = false;
        SortHand();
    }

    private void DealHandCards(CardStruct[] cards)
    {
        CalculateContentWidth(cards.Length);
        foreach (CardStruct card in cards)
        {
            MakeHandCard(card);
        }
        SortHand();
    }

    private void DealShownCards(CardStruct[] cards)
    {
        foreach (CardStruct card in cards)
        {
            shownCards.Add(MakeCard(card, shownCardsTransform));
        }
    }

    private void DealHiddenCards(CardStruct[] cards)
    {
        foreach (CardStruct card in cards)
        {
            CardObject cardObject = MakeCard(card, hiddenCardsTransform);
            cardObject.setCardStructHidden(card);
            cardObject.button.interactable = false;
            hiddenCards.Add(cardObject);
        }

    }

    private void DrawCards(CardStruct[] cards)
    {
        CalculateContentWidth(handCards.Count + cards.Length);
        DeSelectAll();
        button.interactable = false;
        foreach (CardStruct card in cards)
        {
            MakeHandCard(card);
        }
        SortHand();
    }

    private void SwapHand(CardStruct[] cards)
    {
        CalculateContentWidth(cards.Length);
        for (int i = handCardsTransform.childCount - 1; i >= 0; i--)
        {
            Destroy(handCardsTransform.GetChild(i).gameObject);
        }
        handCards.Clear();

        foreach (CardStruct card in cards)
        {
            MakeHandCard(card);
        }

        SortHand();
    }

    private void MoveHiddenCard(CardStruct[] cards)
    {
        CalculateContentWidth(handCards.Count + cards.Length);
        DeSelectAll();
        CardStruct card = cards[0];
        RemoveCard(card, hiddenCards);
        MakeHandCard(card);
        SetInteractablity();
    }

    private void MoveShownCard(CardStruct[] cards)
    {
        CalculateContentWidth(handCards.Count + cards.Length);
        DeSelectAll();
        CardStruct card = cards[0];
        RemoveCard(card, shownCards);
        MakeHandCard(card);
        SetInteractablity();
    }

    private void PlayCards(CardStruct[] cards)
    {
        CalculateContentWidth(handCards.Count - cards.Length);
        DeSelectAll();
        foreach (CardStruct card in cards)
        {
            RemoveCard(card, handCards);
        }
    }

    [SerializeField] private float cardSpacing;
    // [SerializeField] private HorizontalCardOverlapper horizontalCardOverlapper;
    private void CalculateContentWidth(int cardCount)
    {
        float cardWidth = cardAspectRatio * ((RectTransform)handCardsTransform.parent).rect.height;
        float cardsWidth = cardCount * (cardWidth + cardSpacing) - cardSpacing;
        float minCardsBoxWidth = ((RectTransform)handCardsTransform.parent).rect.width;
        if (cardsWidth < minCardsBoxWidth) cardsWidth = minCardsBoxWidth;
        handCardsTransform.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Left, 0, cardsWidth);
    }

    private void MakeHandCard(CardStruct card)
    {
        handCards.Add(MakeCard(card, handCardsTransform));
    }

    private CardObject MakeCard(CardStruct card, Transform parent)
    {
        GameObject gameObject = Instantiate(cardPrefab, parent);
        CardObject cardObject = gameObject.GetComponent<CardObject>();
        cardObject.setCardStruct(card);
        cardObject.onSelected += ReceiveSelect;
        return cardObject;
    }

    private void ReceiveSelect(object sender, EventArgs e)
    {
        CardObject cardObject = (CardObject)sender;
        if (isSetup)
        {
            if (!selectedCards.Contains(cardObject))
            {
                SelectCard(cardObject);
                if (handCards.Contains(cardObject))
                {
                    SetCardsInteract(handCards, false);
                }
                else if (shownCards.Contains(cardObject))
                {
                    SetCardsInteract(shownCards, false);

                }
                cardObject.button.interactable = true;
            }
            else
            {
                DeSelectCard(cardObject);
                if (handCards.Contains(cardObject))
                {
                    SetCardsInteract(handCards, true);
                }
                else if (shownCards.Contains(cardObject))
                {
                    SetCardsInteract(shownCards, true);
                }

            }

            button.interactable = selectedCards.Count == 2;
        }
        else
        {

            if (handCards.Contains(cardObject))
            {

                if (selectedCards.Count <= 0)
                {
                    SelectCard(cardObject);
                    foreach (CardObject card in handCards)
                    {
                        card.button.interactable = card.cardStruct.value == cardObject.cardStruct.value;
                    }
                    button.interactable = true;
                }
                else if (selectedCards.Contains(cardObject))
                {
                    if (selectedCards.Count == 1)
                    {
                        foreach (CardObject card in handCards)
                        {
                            card.button.interactable = playPile.ValidCard(card.cardStruct.value);
                        }
                        button.interactable = false;
                    }
                    DeSelectCard(cardObject);

                }
                else
                {
                    SelectCard(cardObject);
                }
            }
            else if (shownCards.Contains(cardObject))
            {
                if (selectedCards.Count <= 0)
                {
                    SetCardsInteract(shownCards, false);
                    cardObject.button.interactable = true;
                    SelectCard(cardObject);
                    button.interactable = true;
                }
                else
                {
                    SetCardsInteract(shownCards, true);
                    DeSelectCard(cardObject);
                    button.interactable = false;
                }
            }
            else if (hiddenCards.Contains(cardObject))
            {
                if (selectedCards.Count <= 0)
                {
                    SetCardsInteract(hiddenCards, false);
                    cardObject.button.interactable = true;
                    SelectCard(cardObject);
                    button.interactable = true;
                }
                else
                {
                    SetCardsInteract(hiddenCards, true);
                    DeSelectCard(cardObject);
                    button.interactable = false;
                }
            }
        }

    }

    [SerializeField] private float selectOffset = 10f;


    private void DeSelectCard(CardObject card)
    {
        selectedCards.Remove(card);
        card.transform.Translate(Vector2.down * selectOffset);
    }

    private void SelectCard(CardObject card)
    {
        selectedCards.Add(card);
        card.transform.Translate(Vector2.up * selectOffset);
    }


    private void DeSelectAll()
    {
        for (int i = selectedCards.Count - 1; i >= 0; i--)
        {
            DeSelectCard(selectedCards[i]);
        }
    }

    private void RemoveCard(CardStruct card, List<CardObject> list)
    {
        var a = list.Find(c => c.cardStruct == card);
        Destroy(a.gameObject);
        list.Remove(a);
    }


    private void PlayerConfirm()
    {
        if (isSetup)
        {
            CardObject shownCard;
            CardObject handCard;
            if (shownCards.Contains(selectedCards[0]))
            {
                shownCard = selectedCards[0];
                handCard = selectedCards[1];
            }
            else
            {
                shownCard = selectedCards[1];
                handCard = selectedCards[0];
            }
            CardStruct[] cards = { shownCard.cardStruct, handCard.cardStruct };
            GameEventData data = new GameEventData((byte)playerID, GameEvent.SwapCards, cards);
            SendData(data);
        }
        else
        {
            if (isShanked)
            {
                GameEventData data = new GameEventData((byte)playerID, GameEvent.Shanked, Array.Empty<CardStruct>());
                SendData(data);
            }
            else if (handCards.Count > 0)
            {
                CardStruct[] cards = selectedCards.Select(c => c.cardStruct).ToArray();
                GameEventData data = new GameEventData((byte)playerID, GameEvent.PlayCards, cards);
                SendData(data);
            }
            else if (shownCards.Count > 0)
            {
                GameEventData data = new GameEventData((byte)playerID, GameEvent.MoveShownCard, new[] { selectedCards[0].cardStruct });
                SendData(data);
            }
            else if (hiddenCards.Count > 0)
            {
                GameEventData data = new GameEventData((byte)playerID, GameEvent.MoveHiddenCard, new[] { selectedCards[0].cardStruct });
                SendData(data);
            }
        }
    }

    private void ReadyConfirm()
    {
        if (!isReady)
        {
            isReady = true;
            DeSelectAll();
            SetCardsInteract(shownCards, false);
            SetCardsInteract(handCards, false);
            button.interactable = false;
        }
        else
        {
            isReady = false;
            SetCardsInteract(shownCards, true);
            SetCardsInteract(handCards, true);
        }

        GameEventData data = new GameEventData((byte)playerID, GameEvent.Ready, Array.Empty<CardStruct>());
        SendData(data);



    }

    private void SendData(Data data)
    {
        WebSocketClientBehaviour.instance.sendData(data);
    }


    private void SetCardsInteract(List<CardObject> cards, bool interactable)
    {
        foreach (CardObject card in cards)
        {
            card.button.interactable = interactable;
        }
    }

    private void SortHand()
    {
        foreach (CardValue value in ClientConfig.sortOrder.Reverse())
        {
            for (int i = 0; i < handCards.Count; i++)
            {
                CardObject card = handCards[i];
                if (card.cardStruct.value != value) continue;
                card.transform.SetSiblingIndex(0);
            }
        }
    }



}