using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

public class PlayPile : MonoBehaviour
{

    private List<CardObject> cards = new();
    [SerializeField] private GameObject cardPrefab;

    [Header("Pile Hints")]
    [SerializeField] private TMP_Text pileHeightText;
    [SerializeField] private CardObject pileHeightCard;
    [SerializeField] private TMP_Text eightCountText;
    [SerializeField] private CardObject eightCountCard;
    [SerializeField] private TMP_Text duplicateCountText;
    [SerializeField] private CardObject duplicateCountCard;

    //private List<Card> selectedCards = new();

    // [SerializeField] private Vector3 selectOffset;

    // private DiscardPile discardPile;

    // public static PlayPile instance;

    // private Player[] cardHands;
    // private bool[] a;


    // private int cardHandIndex=0;

    private void Awake()
    {
        // instance=this;
        // cardHands=FindObjectsByType<Player>(FindObjectsSortMode.None);
        // GameManager.playPile=this;

    }

    private void ReceiveData(object _, Data data)
    {
        if (!data.isGameEventData()) return;
        GameEventData gameEventData = data.GetGameEventData();
        switch (gameEventData.gameEvent)
        {
            case GameEvent.PlayCards:
                // cards = e.cards.Concat(cards).ToList();
                foreach (CardStruct card in gameEventData.cards.Reverse())
                {
                    cards.Insert(0, MakeCard(card));
                }
                break;
            case GameEvent.ClearCards:
                // cards = cards.Except(e.cards).ToList(); 
                foreach (CardStruct card in gameEventData.cards)
                {
                    CardObject cardObject = cards.Find(c => c.cardStruct == card);
                    cards.Remove(cardObject);
                    Destroy(cardObject.gameObject);
                }
                break;
            case GameEvent.Shanked:
                foreach (CardObject card in cards)
                {
                    Destroy(card.gameObject);
                }
                cards.Clear();
                break;
            default:
                return;
        }
        UpdateHints();
    }

    private void UpdateHints()
    {
        if (cards.Count == 0)
        {
            pileHeightCard.gameObject.SetActive(false);
            pileHeightText.text = "";
            eightCountCard.gameObject.SetActive(false);
            eightCountText.text = "";
            duplicateCountCard.gameObject.SetActive(false);
            duplicateCountText.text = "";
            return;
        }
        int index = 0;
        pileHeightText.SetText("{0}", cards.Count);
        int eightCount = 0;
        int duplicateCount = 0;
        CardValue? duplicateCardValue = null;
        while (index < cards.Count)
        {
            CardValue cardValue = cards[index].cardStruct.value;
            if (!duplicateCardValue.HasValue)
            {
                if (cardValue == CardValue.Eight)
                {
                    eightCount++;
                    index++;
                    continue;
                }
                else duplicateCardValue = cardValue;
            }

            if (cardValue == duplicateCardValue)
            {
                duplicateCount++;
                index++;
                continue;
            }
            else
            {
                break;
            }
        }

        pileHeightCard.gameObject.SetActive(true);

        if (eightCount > 0)
        {
            eightCountCard.gameObject.SetActive(true);
            eightCountText.SetText("{0}", eightCount);
        }
        else
        {
            eightCountCard.gameObject.SetActive(false);
            eightCountText.text = "";
        }

        if (duplicateCount > 0)
        {
            duplicateCountCard.gameObject.SetActive(true);
            duplicateCountCard.setCardStruct(new CardStruct((CardValue)duplicateCardValue, CardSuit.Spades, CardDeck.One));
            duplicateCountText.SetText("{0}", duplicateCount);
        }
    }

    private CardObject MakeCard(CardStruct card)
    {
        GameObject gameObject = Instantiate(cardPrefab, transform);
        gameObject.transform.SetSiblingIndex(transform.childCount - 1);
        CardObject cardObject = gameObject.GetComponent<CardObject>();
        cardObject.setCardStruct(card);
        return cardObject;
    }

    private void Start()
    {
        WebSocketClientBehaviour.instance.onDataReceived += ReceiveData;
        // cardHands[cardHandIndex].StartTurn();
    }


    public bool ValidCard(CardValue card)
    {
        if (card == CardValue.Two || card == CardValue.Eight || card == CardValue.Ten || card == CardValue.Joker) return true;
        if (!cards.Any()) return true;
        CardValue comparisonCard = cards[0].cardStruct.value;
        for (int i = 0; comparisonCard == CardValue.Eight; i++)
        {
            if (i == cards.Count) return true;
            comparisonCard = cards[i].cardStruct.value;
        }
        if (comparisonCard == CardValue.Two || comparisonCard == CardValue.Three) return true;
        if (comparisonCard == CardValue.Seven)
        {
            return comparisonCard.IsGreaterThanOrEqualTo(card);
        }
        else
        {
            return card.IsGreaterThanOrEqualTo(comparisonCard);
        }
    }



}