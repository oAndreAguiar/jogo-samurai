using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Menu inicial: Jogar, Manual de Criaturas, Habilidades e Fusões.
/// Troca entre o painel principal e as páginas de coleção.
/// Jogar abre a escolha de fase: um botão por região do GameCatalog (criados ao abrir o menu,
/// copiando o botão Jogar) e Voltar.
/// </summary>
public class MainMenu : MonoBehaviour
{
    [SerializeField] private string gameSceneName = "Prototype";

    [Header("Painéis")]
    [SerializeField] private GameObject mainPanel;
    [SerializeField] private CollectionPage creaturesPage;
    [SerializeField] private CollectionPage upgradesPage;
    [SerializeField] private CollectionPage recipesPage;

    [Header("Botões")]
    [SerializeField] private Button playButton;
    [SerializeField] private Button creaturesButton;
    [SerializeField] private Button upgradesButton;
    [SerializeField] private Button recipesButton;

    [SerializeField] private Text profileText;

    // Escolha de fase (montada por código ao abrir o menu)
    private readonly List<GameObject> mainButtons = new List<GameObject>();
    private readonly List<GameObject> regionButtons = new List<GameObject>();
    private bool choosingRegion;

    private void Awake()
    {
        // Garante tempo normal (o jogo pode ter voltado pausado de uma tela de fim)
        Time.timeScale = 1f;

        playButton.onClick.AddListener(OpenRegionChoice);
        creaturesButton.onClick.AddListener(() => Open(creaturesPage));
        upgradesButton.onClick.AddListener(() => Open(upgradesPage));
        recipesButton.onClick.AddListener(() => Open(recipesPage));
        creaturesPage.BackRequested += ShowMain;
        upgradesPage.BackRequested += ShowMain;
        recipesPage.BackRequested += ShowMain;

        mainButtons.Add(playButton.gameObject);
        mainButtons.Add(creaturesButton.gameObject);
        mainButtons.Add(upgradesButton.gameObject);
        mainButtons.Add(recipesButton.gameObject);
        BuildRegionButtons();
    }

    private void Update()
    {
        if (choosingRegion && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            ShowMain();
        }
    }

    private void Start()
    {
        ShowMain();
        ProfileData p = PlayerProfile.Data;
        profileText.text = string.Format("Conta Nv {0}   ·   Moedas {1}   ·   Partidas {2}",
            PlayerProfile.AccountLevel, p.coins, p.runsPlayed);
    }

    public void Play(RegionData region)
    {
        RegionSelection.Current = region;
        SceneManager.LoadScene(gameSceneName);
    }

    // Um botão por fase, no lugar dos botões do menu, e Voltar por último
    private void BuildRegionButtons()
    {
        List<RegionData> regions = creaturesPage.Catalog.regions;
        RectTransform template = (RectTransform)playButton.transform;
        float step = 115f;
        for (int i = 0; i <= regions.Count; i++)
        {
            bool isBack = i == regions.Count;
            Button button = Instantiate(playButton, template.parent);
            button.name = isBack ? "RegionBackButton" : "RegionButton_" + i;
            button.onClick.RemoveAllListeners();
            RectTransform rt = (RectTransform)button.transform;
            rt.anchoredPosition = template.anchoredPosition + new Vector2(0f, -step * i);
            Text label = button.GetComponentInChildren<Text>();
            if (isBack)
            {
                label.text = "Voltar (Esc)";
                button.onClick.AddListener(ShowMain);
            }
            else
            {
                RegionData region = regions[i];
                label.text = region.menuLabel + ": " + region.displayName;
                button.onClick.AddListener(() => Play(region));
            }
            button.gameObject.SetActive(false);
            regionButtons.Add(button.gameObject);
        }
    }

    private void OpenRegionChoice()
    {
        SetRegionChoice(true);
    }

    private void SetRegionChoice(bool show)
    {
        choosingRegion = show;
        foreach (GameObject go in mainButtons) go.SetActive(!show);
        foreach (GameObject go in regionButtons) go.SetActive(show);
    }

    private void Open(CollectionPage page)
    {
        mainPanel.SetActive(false);
        creaturesPage.gameObject.SetActive(page == creaturesPage);
        upgradesPage.gameObject.SetActive(page == upgradesPage);
        recipesPage.gameObject.SetActive(page == recipesPage);
        page.Open();
    }

    private void ShowMain()
    {
        mainPanel.SetActive(true);
        SetRegionChoice(false);
        creaturesPage.gameObject.SetActive(false);
        upgradesPage.gameObject.SetActive(false);
        recipesPage.gameObject.SetActive(false);
    }
}
