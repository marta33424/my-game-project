using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    [Header("Системи")]
    public GameManager gameManager;
    public CardSystem cardSystem;
    public EnergySystem energySystem;

    [Header("HP фортець")]
    public Health playerMainTowerHealth;
    public Health enemyMainTowerHealth;
    public TMP_Text playerMainHpText;
    public TMP_Text enemyMainHpText;

    [Header("Енергія та таймер")]
    public TMP_Text energyText;
    public TMP_Text timerText;
    public float matchDurationSeconds = 240f;

    [Header("Вибір дороги")]
    public Button leftLaneButton;
    public Button rightLaneButton;

    [Header("Карти в руці (4 слоти)")]
    public List<Button> cardButtons = new List<Button>();
    public List<TMP_Text> cardLabels = new List<TMP_Text>();
    public List<Image> cardIcons = new List<Image>();

    [Header("Екран результату матчу")]
    public GameObject resultPanel;
    public TMP_Text resultTitleText;
    public TMP_Text resultReasonText;
    public TMP_Text resultStatsText;
    public Button restartButton;

    [Header("Кольори стану іконок карт")]
    public Color activeIconColor = Color.white;
    public Color disabledIconColor = new Color(0.4f, 0.4f, 0.4f, 1f);
    public Color selectedSpellIconColor = new Color(1f, 0.92f, 0.4f, 1f);

    private bool selectedLeftLane = true;
    private float remainingTime;
    private int pendingSpellHandIndex = -1;

    void Start()
    {
        MatchStats.Reset();

        if (gameManager == null)
        {
            gameManager = FindFirstObjectByType<GameManager>();
        }

        if (cardSystem == null)
        {
            cardSystem = FindFirstObjectByType<CardSystem>();
        }

        if (energySystem == null)
        {
            energySystem = FindFirstObjectByType<EnergySystem>();
        }

        remainingTime = gameManager != null ? gameManager.matchDurationSeconds : matchDurationSeconds;

        if (resultPanel != null)
        {
            resultPanel.SetActive(false);
        }

        if (restartButton != null)
        {
            restartButton.onClick.AddListener(OnRestartClicked);
        }

        if (leftLaneButton != null)
        {
            leftLaneButton.onClick.AddListener(() => SetLane(true));
        }

        if (rightLaneButton != null)
        {
            rightLaneButton.onClick.AddListener(() => SetLane(false));
        }

        for (int i = 0; i < cardButtons.Count; i++)
        {
            int index = i;
            if (cardButtons[i] != null)
            {
                cardButtons[i].onClick.AddListener(() => OnCardClicked(index));
            }
        }

        RefreshUI();
    }

    void Update()
    {
        if (gameManager != null)
        {
            remainingTime = gameManager.RemainingTime;
        }
        else if (remainingTime > 0f)
        {
            remainingTime -= Time.deltaTime;
            if (remainingTime < 0f) remainingTime = 0f;
        }

        bool matchEnded = GameManager.IsMatchEnded;

        if (!matchEnded)
        {
            if (energySystem != null)
            {
                energySystem.UpdateLastMinuteByRemainingTime(remainingTime);
            }

            HandleSpellTargetingInput();
        }
        else
        {
            pendingSpellHandIndex = -1;
        }

        RefreshUI();
    }

    private void OnRestartClicked()
    {
        MatchStats.Reset();

        if (gameManager != null)
        {
            gameManager.RestartMatch();
        }
        else
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex
            );
        }
    }

    private void HandleSpellTargetingInput()
    {
        if (pendingSpellHandIndex < 0)
        {
            return;
        }

        if (cardSystem == null || !cardSystem.IsSpellCard(pendingSpellHandIndex) || !cardSystem.CanPlayCard(pendingSpellHandIndex))
        {
            pendingSpellHandIndex = -1;
            return;
        }

        if (Input.GetMouseButtonDown(1))
        {
            pendingSpellHandIndex = -1;
            return;
        }

        if (Input.GetMouseButtonDown(0))
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                return;
            }

            Camera cam = Camera.main;
            if (cam != null)
            {
                Vector3 worldPos = cam.ScreenToWorldPoint(Input.mousePosition);
                worldPos.z = 0f;
                cardSystem.CastSpellFromHand(pendingSpellHandIndex, worldPos);
                MatchStats.RegisterCardPlayed();
            }

            pendingSpellHandIndex = -1;
        }
    }

    public void SetLane(bool isLeft)
    {
        selectedLeftLane = isLeft;
        RefreshUI();
    }

    private void OnCardClicked(int handIndex)
    {
        if (GameManager.IsMatchEnded || cardSystem == null) return;

        if (cardSystem.IsSpellCard(handIndex))
        {
            if (!cardSystem.CanPlayCard(handIndex))
            {
                return;
            }

            pendingSpellHandIndex = (pendingSpellHandIndex == handIndex) ? -1 : handIndex;
            RefreshUI();
            return;
        }

        if (!cardSystem.CanPlayCard(handIndex))
        {
            return;
        }

        pendingSpellHandIndex = -1;
        cardSystem.SpawnUnitFromHand(handIndex, selectedLeftLane);
        MatchStats.RegisterCardPlayed();
        RefreshUI();
    }

    private void RefreshUI()
    {
        bool matchEnded = GameManager.IsMatchEnded;

        if (timerText != null)
        {
            int totalSeconds = Mathf.CeilToInt(remainingTime);
            int minutes = totalSeconds / 60;
            int seconds = totalSeconds % 60;
            timerText.text = $"{minutes:00}:{seconds:00}";
        }

        if (enemyMainHpText != null)
        {
            int hp = enemyMainTowerHealth != null ? Mathf.Max(0, enemyMainTowerHealth.hp) : 0;
            enemyMainHpText.text = $"Enemy: {hp}";
        }

        if (playerMainHpText != null)
        {
            int hp = playerMainTowerHealth != null ? Mathf.Max(0, playerMainTowerHealth.hp) : 0;
            playerMainHpText.text = $"Player: {hp}";
        }

        if (energyText != null && energySystem != null)
        {
            int currentEnergy = Mathf.FloorToInt(energySystem.currentEnergy);
            int maxEnergy = Mathf.FloorToInt(energySystem.maxEnergy);
            energyText.text = $"Energy: {currentEnergy} / {maxEnergy}";
        }

        if (leftLaneButton != null)
        {
            leftLaneButton.interactable = !matchEnded && !selectedLeftLane;
        }

        if (rightLaneButton != null)
        {
            rightLaneButton.interactable = !matchEnded && selectedLeftLane;
        }

        if (cardSystem != null)
        {
            for (int i = 0; i < cardButtons.Count; i++)
            {
                Button btn = cardButtons[i];
                if (btn == null) continue;

                CardDefinition card = cardSystem.GetHandCard(i);
                TMP_Text label = i < cardLabels.Count ? cardLabels[i] : null;
                Image icon = i < cardIcons.Count ? cardIcons[i] : null;

                if (card != null)
                {
                    int cost = card.GetEnergyCost();
                    if (label != null)
                    {
                        label.text = $"{card.GetDisplayName()}\n({cost})";
                    }

                    Sprite cardSprite = card.GetIcon();
                    Vector2 targetIconSize = card.GetIconSize();

                    if (icon != null)
                    {
                        icon.preserveAspect = true;

                        if (cardSprite != null)
                        {
                            icon.sprite = cardSprite;
                        }

                        if (targetIconSize.x > 0f && targetIconSize.y > 0f)
                        {
                            icon.rectTransform.sizeDelta = targetIconSize;
                        }
                    }

                    bool canPlay = !matchEnded && cardSystem.CanPlayCard(i);
                    btn.interactable = canPlay;

                    if (icon != null)
                    {
                        if (!canPlay)
                        {
                            icon.color = disabledIconColor;
                        }
                        else if (pendingSpellHandIndex == i)
                        {
                            icon.color = selectedSpellIconColor;
                        }
                        else
                        {
                            icon.color = activeIconColor;
                        }
                    }
                }
                else
                {
                    if (label != null)
                    {
                        label.text = "-";
                    }
                    btn.interactable = false;

                    if (icon != null)
                    {
                        icon.color = disabledIconColor;
                    }
                }
            }
        }

        // Оновлення екрана результату
        if (resultPanel != null)
        {
            resultPanel.SetActive(matchEnded);
        }

        if (matchEnded && gameManager != null)
        {
            float baseDuration = gameManager.matchDurationSeconds;
            float elapsed = Mathf.Max(0f, baseDuration - remainingTime);
            MatchStats.SetMatchDuration(elapsed);

            if (resultTitleText != null)
            {
                resultTitleText.text = gameManager.CurrentResult.ToString().ToUpper();
            }

            if (resultReasonText != null)
            {
                resultReasonText.text = gameManager.ResultReason;
            }

            if (resultStatsText != null)
            {
                resultStatsText.text = MatchStats.FormatStatsText();
            }
        }
    }
}