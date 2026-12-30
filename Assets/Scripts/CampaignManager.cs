using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FightFace
{
    /// <summary>
    /// Gestiona el Modo Arcade (Escalera de 10 etapas con puntaje, récord y Jefe Final)
    /// y el Modo Historia (5 capítulos con diálogos tipo novela visual, retratos, voces
    /// de presentación grabadas y epílogo único para cada uno de los 10 luchadores).
    /// </summary>
    public class CampaignManager : MonoBehaviour
    {
        public static CampaignManager Instance { get; private set; }

        public enum CampaignType
        {
            None = 0,
            Arcade = 1,
            Story = 2
        }

        [Header("Estado de Campaña")]
        public CampaignType activeCampaign = CampaignType.None;
        public FighterBodyType playerBody = FighterBodyType.Musculoso;
        public int currentStageIndex = 0;
        public int arcadeScore = 0;
        public int highScore = 0;

        public bool IsCampaignActive => activeCampaign != CampaignType.None;

        private readonly List<FighterBodyType> arcadeLadder = new List<FighterBodyType>();
        private readonly List<StoryChapter> storyChapters = new List<StoryChapter>();

        // UI: Torre Arcade
        private GameObject arcadePanel;
        private Text arcadeScoreText;
        private Text arcadeHeaderText;
        private Image arcadeP1Portrait;
        private Image arcadeP2Portrait;
        private Text arcadeVsText;
        private Image[] arcadeRowBgs;
        private Text[] arcadeRowTexts;
        private Button arcadeFightButton;

        // UI: Cutscene de Historia
        private GameObject storyCutscenePanel;
        private Image storyStageBg;
        private Text storyChapterTitleText;
        private Image storyLeftPortrait;
        private Image storyRightPortrait;
        private Outline storyLeftOutline;
        private Outline storyRightOutline;
        private Text storySpeakerText;
        private Text storyDialogueText;
        private Text storyHintText;
        private int currentDialogueIndex = 0;
        private StoryChapter activeChapter;
        private bool storyPlayedP1Intro = false;
        private bool storyPlayedP2Intro = false;

        // UI: Epílogo de Historia
        private GameObject storyEpiloguePanel;
        private Image epiloguePortrait;
        private Text epilogueTitleText;
        private Text epilogueBodyText;
        private Text epilogueStatsText;

        // UI: Continuar / Derrota en Campaña
        private GameObject continuePanel;
        private Text continueTitleText;
        private Text continueSubText;
        private Text continueTimerText;
        private bool isContinueActive = false;
        private Coroutine continueRoutine;

        private Font uiFont;

        [Serializable]
        private class StoryLine
        {
            public bool isPlayerSpeaking;
            public string speaker;
            public string text;
        }

        [Serializable]
        private class StoryChapter
        {
            public int number;
            public string title;
            public FighterBodyType opponent;
            public StageType stage;
            public float cpuDifficulty;
            public List<StoryLine> lines = new List<StoryLine>();
        }

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
                return;
            }

            highScore = PlayerPrefs.GetInt("FF_ArcadeHighScore", 0);
            uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        private void Update()
        {
            if (isContinueActive)
            {
                if (FightInput.GetConfirm())
                {
                    OnContinueRetryClicked();
                }
                else if (FightInput.GetMenuToggle())
                {
                    OnReturnToMenuClicked();
                }
                return;
            }

            if (storyCutscenePanel != null && storyCutscenePanel.activeSelf)
            {
                if (FightInput.GetConfirm())
                {
                    AdvanceStoryDialogue();
                }
                else if (FightInput.GetMenuToggle())
                {
                    SkipStoryCutsceneAndFight();
                }
                return;
            }

            if (arcadePanel != null && arcadePanel.activeSelf)
            {
                if (FightInput.GetConfirm())
                {
                    StartCurrentArcadeStage();
                }
                else if (FightInput.GetMenuToggle())
                {
                    OnReturnToMenuClicked();
                }
                return;
            }

            if (storyEpiloguePanel != null && storyEpiloguePanel.activeSelf)
            {
                if (FightInput.GetConfirm() || FightInput.GetMenuToggle())
                {
                    OnReturnToMenuClicked();
                }
            }
        }

        public void CancelCampaign()
        {
            activeCampaign = CampaignType.None;
            isContinueActive = false;
            if (continueRoutine != null) { StopCoroutine(continueRoutine); continueRoutine = null; }
            CloseAllOverlays();
        }

        public void CloseAllOverlays()
        {
            if (arcadePanel != null) arcadePanel.SetActive(false);
            if (storyCutscenePanel != null) storyCutscenePanel.SetActive(false);
            if (storyEpiloguePanel != null) storyEpiloguePanel.SetActive(false);
            if (continuePanel != null) continuePanel.SetActive(false);
        }

        // ==================== CONSTRUCCIÓN DE UI ====================

        public void BuildUI(Transform canvas)
        {
            if (uiFont == null) uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            BuildArcadeLadderUI(canvas);
            BuildStoryCutsceneUI(canvas);
            BuildStoryEpilogueUI(canvas);
            BuildCampaignContinueUI(canvas);
        }

        private void BuildArcadeLadderUI(Transform canvas)
        {
            arcadePanel = new GameObject("Panel_ArcadeLadder");
            arcadePanel.transform.SetParent(canvas, false);
            var rt = arcadePanel.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var bg = arcadePanel.AddComponent<Image>();
            bg.color = new Color(0.05f, 0.04f, 0.12f, 0.98f);
            bg.raycastTarget = true;

            // Título
            var titleGo = CreateLabel(arcadePanel.transform, "ArcadeHeader", "MODO ARCADE - TORRE DE 10 COMBATES",
                new Vector2(0.04f, 0.88f), new Vector2(0.96f, 0.96f), 30, FontStyle.Bold, new Color(1f, 0.88f, 0.22f), TextAnchor.MiddleCenter);
            arcadeHeaderText = titleGo;

            arcadeScoreText = CreateLabel(arcadePanel.transform, "ArcadeScore", "PUNTAJE: 0   •   RECORD: 0",
                new Vector2(0.05f, 0.82f), new Vector2(0.95f, 0.88f), 17, FontStyle.Bold, new Color(0.55f, 0.90f, 1f), TextAnchor.MiddleCenter);

            // Mitad izquierda: Retratos J1 vs Rival
            var leftCard = CreateBox(arcadePanel.transform, "MatchPreview", new Vector2(0.05f, 0.22f), new Vector2(0.45f, 0.78f), new Color(0.08f, 0.10f, 0.20f, 0.96f));
            CreateLabel(leftCard.transform, "PreviewTitle", "PROXIMO COMBATE", new Vector2(0.05f, 0.86f), new Vector2(0.95f, 0.96f), 19, FontStyle.Bold, new Color(1f, 0.78f, 0.20f), TextAnchor.MiddleCenter);

            var p1Go = new GameObject("P1Portrait");
            p1Go.transform.SetParent(leftCard.transform, false);
            var p1Rt = p1Go.AddComponent<RectTransform>();
            p1Rt.anchorMin = new Vector2(0.06f, 0.28f); p1Rt.anchorMax = new Vector2(0.44f, 0.80f);
            p1Rt.offsetMin = Vector2.zero; p1Rt.offsetMax = Vector2.zero;
            arcadeP1Portrait = p1Go.AddComponent<Image>();
            arcadeP1Portrait.preserveAspect = true;
            var p1Out = p1Go.AddComponent<Outline>();
            p1Out.effectColor = new Color(1f, 0.30f, 0.20f); p1Out.effectDistance = new Vector2(3, 3);

            var p2Go = new GameObject("P2Portrait");
            p2Go.transform.SetParent(leftCard.transform, false);
            var p2Rt = p2Go.AddComponent<RectTransform>();
            p2Rt.anchorMin = new Vector2(0.56f, 0.28f); p2Rt.anchorMax = new Vector2(0.94f, 0.80f);
            p2Rt.offsetMin = Vector2.zero; p2Rt.offsetMax = Vector2.zero;
            arcadeP2Portrait = p2Go.AddComponent<Image>();
            arcadeP2Portrait.preserveAspect = true;
            var p2Out = p2Go.AddComponent<Outline>();
            p2Out.effectColor = new Color(0.20f, 0.65f, 1f); p2Out.effectDistance = new Vector2(3, 3);

            CreateLabel(leftCard.transform, "VsBadge", "VS", new Vector2(0.42f, 0.44f), new Vector2(0.58f, 0.64f), 28, FontStyle.Bold, new Color(1f, 0.85f, 0.15f), TextAnchor.MiddleCenter);
            arcadeVsText = CreateLabel(leftCard.transform, "VsNames", "", new Vector2(0.05f, 0.06f), new Vector2(0.95f, 0.24f), 16, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);

            // Mitad derecha: Escalera de 10 combates
            var ladderCard = CreateBox(arcadePanel.transform, "LadderList", new Vector2(0.48f, 0.22f), new Vector2(0.95f, 0.78f), new Color(0.07f, 0.08f, 0.16f, 0.96f));
            arcadeRowBgs = new Image[10];
            arcadeRowTexts = new Text[10];
            for (int i = 0; i < 10; i++)
            {
                // Fila 9 (Jefe Final) arriba, fila 0 abajo
                float yMin = 0.04f + i * 0.092f;
                float yMax = yMin + 0.082f;
                var row = CreateBox(ladderCard.transform, $"StageRow_{i + 1}", new Vector2(0.04f, yMin), new Vector2(0.96f, yMax), new Color(0.14f, 0.16f, 0.26f, 0.95f));
                arcadeRowBgs[i] = row.GetComponent<Image>();
                arcadeRowTexts[i] = CreateLabel(row.transform, "Text", "", new Vector2(0.03f, 0f), new Vector2(0.97f, 1f), 14, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
            }

            // Botones inferiores
            arcadeFightButton = CreateButton(arcadePanel.transform, "Btn_ArcadeFight", "PELEAR ETAPA [ENTER]",
                new Vector2(0.20f, 0.06f), new Vector2(0.56f, 0.16f), new Color(0.94f, 0.28f, 0.10f), 20, StartCurrentArcadeStage);
            CreateButton(arcadePanel.transform, "Btn_ArcadeBack", "SALIR AL MENU [ESC]",
                new Vector2(0.60f, 0.06f), new Vector2(0.84f, 0.16f), new Color(0.28f, 0.30f, 0.40f), 17, OnReturnToMenuClicked);

            arcadePanel.SetActive(false);
        }

        private void BuildStoryCutsceneUI(Transform canvas)
        {
            storyCutscenePanel = new GameObject("Panel_StoryCutscene");
            storyCutscenePanel.transform.SetParent(canvas, false);
            var rt = storyCutscenePanel.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var rootBg = storyCutscenePanel.AddComponent<Image>();
            rootBg.color = new Color(0.03f, 0.03f, 0.08f, 0.99f);
            rootBg.raycastTarget = true;

            // Fondo del escenario atenuado
            var bgGo = new GameObject("StageBackdrop");
            bgGo.transform.SetParent(storyCutscenePanel.transform, false);
            var bgRt = bgGo.AddComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero; bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero; bgRt.offsetMax = Vector2.zero;
            storyStageBg = bgGo.AddComponent<Image>();
            storyStageBg.color = new Color(0.45f, 0.42f, 0.52f, 0.55f);
            storyStageBg.raycastTarget = false;

            // Cabecera de capítulo
            var headBox = CreateBox(storyCutscenePanel.transform, "ChapterHeader", new Vector2(0.08f, 0.85f), new Vector2(0.92f, 0.95f), new Color(0.22f, 0.06f, 0.30f, 0.92f));
            storyChapterTitleText = CreateLabel(headBox.transform, "Title", "CAPITULO 1", Vector2.zero, Vector2.one, 26, FontStyle.Bold, new Color(1f, 0.88f, 0.25f), TextAnchor.MiddleCenter);

            // Retrato Izquierdo (Jugador 1)
            var leftGo = new GameObject("StoryLeftPortrait");
            leftGo.transform.SetParent(storyCutscenePanel.transform, false);
            var lRt = leftGo.AddComponent<RectTransform>();
            lRt.anchorMin = new Vector2(0.07f, 0.36f); lRt.anchorMax = new Vector2(0.32f, 0.80f);
            lRt.offsetMin = Vector2.zero; lRt.offsetMax = Vector2.zero;
            storyLeftPortrait = leftGo.AddComponent<Image>();
            storyLeftPortrait.preserveAspect = true;
            storyLeftOutline = leftGo.AddComponent<Outline>();
            storyLeftOutline.effectColor = new Color(1f, 0.85f, 0.2f);
            storyLeftOutline.effectDistance = new Vector2(5, 5);

            // Retrato Derecho (Rival)
            var rightGo = new GameObject("StoryRightPortrait");
            rightGo.transform.SetParent(storyCutscenePanel.transform, false);
            var rRt = rightGo.AddComponent<RectTransform>();
            rRt.anchorMin = new Vector2(0.68f, 0.36f); rRt.anchorMax = new Vector2(0.93f, 0.80f);
            rRt.offsetMin = Vector2.zero; rRt.offsetMax = Vector2.zero;
            storyRightPortrait = rightGo.AddComponent<Image>();
            storyRightPortrait.preserveAspect = true;
            storyRightOutline = rightGo.AddComponent<Outline>();
            storyRightOutline.effectColor = new Color(0.25f, 0.55f, 0.95f);
            storyRightOutline.effectDistance = new Vector2(3, 3);

            // Caja de diálogo inferior estilo novela visual arcade
            var dlgBox = CreateBox(storyCutscenePanel.transform, "DialogueBox", new Vector2(0.06f, 0.14f), new Vector2(0.94f, 0.35f), new Color(0.06f, 0.08f, 0.18f, 0.96f));
            var dlgOut = dlgBox.AddComponent<Outline>();
            dlgOut.effectColor = new Color(1f, 0.84f, 0.22f); dlgOut.effectDistance = new Vector2(3, 3);

            storySpeakerText = CreateLabel(dlgBox.transform, "Speaker", "", new Vector2(0.04f, 0.70f), new Vector2(0.96f, 0.96f), 20, FontStyle.Bold, new Color(1f, 0.86f, 0.22f), TextAnchor.MiddleLeft);
            storyDialogueText = CreateLabel(dlgBox.transform, "Line", "", new Vector2(0.04f, 0.16f), new Vector2(0.96f, 0.70f), 22, FontStyle.Normal, Color.white, TextAnchor.MiddleLeft);
            storyHintText = CreateLabel(dlgBox.transform, "Hint", "1 / 3", new Vector2(0.75f, 0.02f), new Vector2(0.97f, 0.20f), 14, FontStyle.Bold, new Color(0.65f, 0.82f, 1f), TextAnchor.MiddleRight);

            // Botones inferiores
            CreateButton(storyCutscenePanel.transform, "Btn_StoryNext", "SIGUIENTE ►",
                new Vector2(0.22f, 0.03f), new Vector2(0.54f, 0.11f), new Color(0.58f, 0.20f, 0.88f), 19, AdvanceStoryDialogue);
            CreateButton(storyCutscenePanel.transform, "Btn_StorySkip", "SALTAR Y PELEAR »",
                new Vector2(0.57f, 0.03f), new Vector2(0.84f, 0.11f), new Color(0.92f, 0.30f, 0.12f), 17, SkipStoryCutsceneAndFight);

            storyCutscenePanel.SetActive(false);
        }

        private void BuildStoryEpilogueUI(Transform canvas)
        {
            storyEpiloguePanel = new GameObject("Panel_StoryEpilogue");
            storyEpiloguePanel.transform.SetParent(canvas, false);
            var rt = storyEpiloguePanel.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var bg = storyEpiloguePanel.AddComponent<Image>();
            bg.color = new Color(0.06f, 0.03f, 0.12f, 0.99f);
            bg.raycastTarget = true;

            epilogueTitleText = CreateLabel(storyEpiloguePanel.transform, "EpilogueTitle", "FINAL DEL MODO HISTORIA",
                new Vector2(0.06f, 0.86f), new Vector2(0.94f, 0.96f), 30, FontStyle.Bold, new Color(1f, 0.88f, 0.22f), TextAnchor.MiddleCenter);

            var pGo = new GameObject("WinnerPortrait");
            pGo.transform.SetParent(storyEpiloguePanel.transform, false);
            var pRt = pGo.AddComponent<RectTransform>();
            pRt.anchorMin = new Vector2(0.38f, 0.48f); pRt.anchorMax = new Vector2(0.62f, 0.83f);
            pRt.offsetMin = Vector2.zero; pRt.offsetMax = Vector2.zero;
            epiloguePortrait = pGo.AddComponent<Image>();
            epiloguePortrait.preserveAspect = true;
            var pOut = pGo.AddComponent<Outline>();
            pOut.effectColor = new Color(1f, 0.85f, 0.2f); pOut.effectDistance = new Vector2(5, 5);

            var card = CreateBox(storyEpiloguePanel.transform, "EpilogueCard", new Vector2(0.10f, 0.20f), new Vector2(0.90f, 0.45f), new Color(0.09f, 0.10f, 0.22f, 0.96f));
            epilogueBodyText = CreateLabel(card.transform, "Body", "", new Vector2(0.04f, 0.24f), new Vector2(0.96f, 0.92f), 20, FontStyle.Normal, Color.white, TextAnchor.MiddleCenter);
            epilogueStatsText = CreateLabel(card.transform, "Stats", "", new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.24f), 16, FontStyle.Bold, new Color(0.55f, 0.92f, 1f), TextAnchor.MiddleCenter);

            CreateButton(storyEpiloguePanel.transform, "Btn_EpilogueTrophy", "CEREMONIA DEL TROFEO",
                new Vector2(0.20f, 0.06f), new Vector2(0.52f, 0.15f), new Color(0.96f, 0.65f, 0.10f), 18, () =>
                {
                    storyEpiloguePanel.SetActive(false);
                    if (TournamentCelebrationUI.Instance != null && BattleManager.Instance != null)
                        TournamentCelebrationUI.Instance.ShowCelebration(BattleManager.Instance.player1);
                    else
                        OnReturnToMenuClicked();
                });
            CreateButton(storyEpiloguePanel.transform, "Btn_EpilogueMenu", "VOLVER AL MENU [ENTER]",
                new Vector2(0.55f, 0.06f), new Vector2(0.82f, 0.15f), new Color(0.28f, 0.30f, 0.42f), 18, OnReturnToMenuClicked);

            storyEpiloguePanel.SetActive(false);
        }

        private void BuildCampaignContinueUI(Transform canvas)
        {
            continuePanel = new GameObject("Panel_CampaignContinue");
            continuePanel.transform.SetParent(canvas, false);
            var rt = continuePanel.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var bg = continuePanel.AddComponent<Image>();
            bg.color = new Color(0.03f, 0.04f, 0.09f, 0.94f);
            bg.raycastTarget = true;

            var box = CreateBox(continuePanel.transform, "CenterBox", new Vector2(0.26f, 0.20f), new Vector2(0.74f, 0.80f), new Color(0.08f, 0.10f, 0.20f, 0.98f));
            var bOut = box.AddComponent<Outline>();
            bOut.effectColor = new Color(1f, 0.30f, 0.18f); bOut.effectDistance = new Vector2(4, 4);

            continueTitleText = CreateLabel(box.transform, "Title", "¿CONTINUAR?", new Vector2(0.05f, 0.78f), new Vector2(0.95f, 0.94f), 28, FontStyle.Bold, new Color(1f, 0.35f, 0.22f), TextAnchor.MiddleCenter);
            continueSubText = CreateLabel(box.transform, "Sub", "", new Vector2(0.06f, 0.62f), new Vector2(0.94f, 0.78f), 17, FontStyle.Normal, Color.white, TextAnchor.MiddleCenter);
            continueTimerText = CreateLabel(box.transform, "Timer", "9", new Vector2(0.30f, 0.28f), new Vector2(0.70f, 0.62f), 88, FontStyle.Bold, new Color(1f, 0.85f, 0.15f), TextAnchor.MiddleCenter);

            CreateButton(box.transform, "Btn_Retry", "REINTENTAR [ENTER]",
                new Vector2(0.06f, 0.07f), new Vector2(0.56f, 0.22f), new Color(0.12f, 0.68f, 0.35f), 17, OnContinueRetryClicked);
            CreateButton(box.transform, "Btn_GiveUp", "SALIR [ESC]",
                new Vector2(0.60f, 0.07f), new Vector2(0.94f, 0.22f), new Color(0.75f, 0.22f, 0.22f), 17, OnReturnToMenuClicked);

            continuePanel.SetActive(false);
        }

        // ==================== MODO ARCADE ====================

        public void StartArcade(FighterBodyType selectedPlayer)
        {
            CloseAllOverlays();
            activeCampaign = CampaignType.Arcade;
            playerBody = selectedPlayer;
            currentStageIndex = 0;
            arcadeScore = 0;
            BuildArcadeLadder(selectedPlayer);
            ShowArcadeLadder();
        }

        private void BuildArcadeLadder(FighterBodyType selectedPlayer)
        {
            arcadeLadder.Clear();
            List<FighterBodyType> pool = new List<FighterBodyType>(CharacterSelectUI.Roster);

            // Jefe Final fijo (Hombre-Máquina o El Musculoso si ya eligió a Hombre-Máquina)
            FighterBodyType boss = (selectedPlayer == FighterBodyType.DosCabezas) ? FighterBodyType.Musculoso : FighterBodyType.DosCabezas;
            pool.Remove(selectedPlayer);
            pool.Remove(boss);

            // Mezclar los 8 rivales restantes
            for (int i = 0; i < pool.Count; i++)
            {
                int r = UnityEngine.Random.Range(i, pool.Count);
                var tmp = pool[i]; pool[i] = pool[r]; pool[r] = tmp;
            }

            // 8 rivales + espejo/sub-jefe + Gran Jefe Final = 10 etapas
            for (int i = 0; i < pool.Count; i++) arcadeLadder.Add(pool[i]);
            arcadeLadder.Add(selectedPlayer); // Etapa 9: Combate Espejo (Sub-Jefe)
            arcadeLadder.Add(boss);           // Etapa 10: Gran Jefe Final en Las Vegas
        }

        private void ShowArcadeLadder()
        {
            if (arcadePanel == null) return;
            Time.timeScale = 0f;
            arcadePanel.transform.SetAsLastSibling();
            arcadePanel.SetActive(true);

            FighterBodyType opp = arcadeLadder[Mathf.Clamp(currentStageIndex, 0, arcadeLadder.Count - 1)];
            string p1Name = FaceLoader.GetFighterDisplayName(playerBody);
            string p2Name = FaceLoader.GetFighterDisplayName(opp);
            StageType stage = (currentStageIndex == 9) ? StageType.MGMGrand : FaceLoader.GetHomeStageForFighter(opp);

            if (arcadeHeaderText != null)
                arcadeHeaderText.text = $"MODO ARCADE - ETAPA {currentStageIndex + 1} DE 10";
            if (arcadeScoreText != null)
                arcadeScoreText.text = $"PUNTAJE: {arcadeScore}   •   RECORD: {highScore}";
            if (arcadeVsText != null)
                arcadeVsText.text = $"{p1Name.ToUpper()}  VS  {p2Name.ToUpper()}\n{ArcadeSkin.Clean(FaceLoader.GetStageDisplayName(stage, opp))}";

            SetFacePortrait(arcadeP1Portrait, playerBody, FaceType.Base);
            SetFacePortrait(arcadeP2Portrait, opp, currentStageIndex == 9 ? FaceType.Enojo : FaceType.Base);

            for (int i = 0; i < 10 && i < arcadeLadder.Count; i++)
            {
                FighterBodyType rowOpp = arcadeLadder[i];
                string rName = FaceLoader.GetFighterDisplayName(rowOpp);
                string tag = (i == 9) ? " [JEFE FINAL]" : (i == 8 ? " [ESPEJO]" : "");
                string status = (i < currentStageIndex) ? "[K.O.] " : (i == currentStageIndex ? "► " : "   ");
                arcadeRowTexts[i].text = $"{status}{i + 1}. {rName.ToUpper()}{tag}";

                if (i < currentStageIndex)
                {
                    arcadeRowBgs[i].color = new Color(0.12f, 0.30f, 0.16f, 0.90f);
                    arcadeRowTexts[i].color = new Color(0.65f, 1f, 0.68f);
                }
                else if (i == currentStageIndex)
                {
                    arcadeRowBgs[i].color = new Color(0.85f, 0.38f, 0.08f, 0.98f);
                    arcadeRowTexts[i].color = new Color(1f, 0.96f, 0.72f);
                }
                else
                {
                    arcadeRowBgs[i].color = (i == 9) ? new Color(0.42f, 0.10f, 0.16f, 0.95f) : new Color(0.14f, 0.16f, 0.26f, 0.92f);
                    arcadeRowTexts[i].color = new Color(0.82f, 0.86f, 0.95f);
                }
            }
        }

        private void StartCurrentArcadeStage()
        {
            if (arcadePanel != null) arcadePanel.SetActive(false);
            Time.timeScale = 1f;

            FighterBodyType opp = arcadeLadder[Mathf.Clamp(currentStageIndex, 0, arcadeLadder.Count - 1)];
            StageType stage = (currentStageIndex == 9) ? StageType.MGMGrand : FaceLoader.GetHomeStageForFighter(opp);
            float difficulty = Mathf.Lerp(0.86f, 1.18f, currentStageIndex / 9f);
            string hudLabel = $"ARCADE {currentStageIndex + 1}/10";

            BattleManager.Instance?.StartCampaignFight(playerBody, opp, stage, difficulty, hudLabel);
        }

        // ==================== MODO HISTORIA ====================

        public void StartStory(FighterBodyType selectedPlayer)
        {
            CloseAllOverlays();
            activeCampaign = CampaignType.Story;
            playerBody = selectedPlayer;
            currentStageIndex = 0;
            arcadeScore = 0;
            BuildStoryChapters(selectedPlayer);
            ShowStoryCutscene(storyChapters[0]);
        }

        private void BuildStoryChapters(FighterBodyType hero)
        {
            storyChapters.Clear();
            List<FighterBodyType> pool = new List<FighterBodyType>(CharacterSelectUI.Roster);
            FighterBodyType finalBoss = (hero == FighterBodyType.DosCabezas) ? FighterBodyType.Musculoso : FighterBodyType.DosCabezas;
            pool.Remove(hero);
            pool.Remove(finalBoss);

            for (int i = 0; i < pool.Count; i++)
            {
                int r = UnityEngine.Random.Range(i, pool.Count);
                var tmp = pool[i]; pool[i] = pool[r]; pool[r] = tmp;
            }

            string heroName = FaceLoader.GetFighterDisplayName(hero);
            string[] chapterTitles =
            {
                "CAPITULO 1: EL DESAFIO INICIAL",
                "CAPITULO 2: CHOQUE DE ESTILOS",
                "CAPITULO 3: EMBOSCADA NOCTURNA",
                "CAPITULO 4: SEMIFINAL SIN REGLAS",
                "CAPITULO 5: LA GRAN FINAL EN LAS VEGAS"
            };

            for (int c = 0; c < 5; c++)
            {
                FighterBodyType opp = (c == 4) ? finalBoss : pool[c];
                string oppName = FaceLoader.GetFighterDisplayName(opp);
                StageType stage = (c == 4) ? StageType.MGMGrand : FaceLoader.GetHomeStageForFighter(opp);

                var ch = new StoryChapter
                {
                    number = c + 1,
                    title = chapterTitles[c],
                    opponent = opp,
                    stage = stage,
                    cpuDifficulty = Mathf.Lerp(0.88f, 1.12f, c / 4f)
                };

                ch.lines.Add(new StoryLine
                {
                    isPlayerSpeaking = true,
                    speaker = heroName.ToUpper(),
                    text = c == 0
                        ? GetStoryOpeningLine(hero)
                        : $"\"{FaceLoader.GetFighterIntroQuote(hero)}\""
                });
                ch.lines.Add(new StoryLine
                {
                    isPlayerSpeaking = false,
                    speaker = oppName.ToUpper(),
                    text = c == 4
                        ? $"Llegaste hasta el final, {heroName}. ¡Pero el cinturón de Fight Face no saldrá de mis manos!"
                        : $"\"{FaceLoader.GetFighterIntroQuote(opp)}\""
                });
                ch.lines.Add(new StoryLine
                {
                    isPlayerSpeaking = true,
                    speaker = heroName.ToUpper(),
                    text = c == 4
                        ? "¡Este es mi momento! Que hable el ring y que el público sea testigo."
                        : $"¡Suficiente charla, {oppName}! ¡Demostremos quién manda aquí!"
                });

                storyChapters.Add(ch);
            }
        }

        private void ShowStoryCutscene(StoryChapter ch)
        {
            if (storyCutscenePanel == null || ch == null) return;
            activeChapter = ch;
            currentDialogueIndex = 0;
            storyPlayedP1Intro = false;
            storyPlayedP2Intro = false;

            Time.timeScale = 0f;
            storyCutscenePanel.transform.SetAsLastSibling();
            storyCutscenePanel.SetActive(true);

            storyChapterTitleText.text = ch.title;
            Sprite stg = FaceLoader.LoadStageSprite(ch.stage, ch.opponent);
            if (stg != null) storyStageBg.sprite = stg;

            SetFacePortrait(storyLeftPortrait, playerBody, FaceType.Base);
            SetFacePortrait(storyRightPortrait, ch.opponent, FaceType.Enojo);

            RenderCurrentDialogueLine();
        }

        private void RenderCurrentDialogueLine()
        {
            if (activeChapter == null || currentDialogueIndex >= activeChapter.lines.Count) return;
            var line = activeChapter.lines[currentDialogueIndex];

            storySpeakerText.text = line.speaker;
            storyDialogueText.text = line.text;
            storyHintText.text = $"{currentDialogueIndex + 1} / {activeChapter.lines.Count}";

            // Resaltar al personaje que habla
            storyLeftOutline.effectColor = line.isPlayerSpeaking ? new Color(1f, 0.85f, 0.2f) : new Color(0.25f, 0.30f, 0.45f, 0.6f);
            storyLeftOutline.effectDistance = line.isPlayerSpeaking ? new Vector2(6, 6) : new Vector2(2, 2);
            storyLeftPortrait.color = line.isPlayerSpeaking ? Color.white : new Color(0.55f, 0.55f, 0.62f);

            storyRightOutline.effectColor = !line.isPlayerSpeaking ? new Color(1f, 0.85f, 0.2f) : new Color(0.25f, 0.30f, 0.45f, 0.6f);
            storyRightOutline.effectDistance = !line.isPlayerSpeaking ? new Vector2(6, 6) : new Vector2(2, 2);
            storyRightPortrait.color = !line.isPlayerSpeaking ? Color.white : new Color(0.55f, 0.55f, 0.62f);

            // Reproducir voz grabada de presentación la primera vez que habla cada personaje en el capítulo
            if (line.isPlayerSpeaking && !storyPlayedP1Intro)
            {
                storyPlayedP1Intro = true;
                PlayFighterCustomOrDefaultVoice(playerBody, VoiceType.Intro);
            }
            else if (!line.isPlayerSpeaking && !storyPlayedP2Intro)
            {
                storyPlayedP2Intro = true;
                PlayFighterCustomOrDefaultVoice(activeChapter.opponent, VoiceType.Intro);
            }
        }

        private void AdvanceStoryDialogue()
        {
            FightAudioManager.Instance?.PlayButtonClick();
            currentDialogueIndex++;
            if (activeChapter == null || currentDialogueIndex >= activeChapter.lines.Count)
            {
                SkipStoryCutsceneAndFight();
            }
            else
            {
                RenderCurrentDialogueLine();
            }
        }

        private void SkipStoryCutsceneAndFight()
        {
            FightAudioManager.Instance?.StopFighterVoice();
            if (storyCutscenePanel != null) storyCutscenePanel.SetActive(false);
            Time.timeScale = 1f;

            if (activeChapter == null) return;
            BattleManager.Instance?.StartCampaignFight(
                playerBody,
                activeChapter.opponent,
                activeChapter.stage,
                activeChapter.cpuDifficulty,
                $"HISTORIA {activeChapter.number}/5"
            );
        }

        // ==================== FINALIZACIÓN DE COMBATES ====================

        public void OnMatchCompleted(bool playerWon, FighterController winner, FighterController loser)
        {
            if (playerWon)
            {
                int hpBonus = (winner != null) ? Mathf.RoundToInt(winner.HealthPercent * 1500f) : 0;
                int comboBonus = (winner != null) ? winner.maxComboHits * 250 : 0;
                arcadeScore += 2000 + hpBonus + comboBonus;
                if (arcadeScore > highScore)
                {
                    highScore = arcadeScore;
                    PlayerPrefs.SetInt("FF_ArcadeHighScore", highScore);
                    PlayerPrefs.Save();
                }

                currentStageIndex++;
                if (activeCampaign == CampaignType.Arcade)
                {
                    if (currentStageIndex >= arcadeLadder.Count)
                    {
                        activeCampaign = CampaignType.None;
                        if (TournamentCelebrationUI.Instance != null)
                        {
                            TournamentCelebrationUI.Instance.ShowCelebration(winner);
                        }
                        else
                        {
                            OnReturnToMenuClicked();
                        }
                    }
                    else
                    {
                        ShowArcadeLadder();
                    }
                }
                else if (activeCampaign == CampaignType.Story)
                {
                    if (currentStageIndex >= storyChapters.Count)
                    {
                        ShowStoryEpilogue();
                    }
                    else
                    {
                        ShowStoryCutscene(storyChapters[currentStageIndex]);
                    }
                }
            }
            else
            {
                StartContinueCountdown();
            }
        }

        private void ShowStoryEpilogue()
        {
            activeCampaign = CampaignType.None;
            Time.timeScale = 0f;
            storyEpiloguePanel.transform.SetAsLastSibling();
            storyEpiloguePanel.SetActive(true);

            string pName = FaceLoader.GetFighterDisplayName(playerBody);
            epilogueTitleText.text = $"EPILOGO - {pName.ToUpper()} CAMPEON";
            epilogueBodyText.text = GetStoryEnding(playerBody, pName);
            epilogueStatsText.text = $"PUNTAJE FINAL: {arcadeScore}   •   RECORD: {highScore}";
            SetFacePortrait(epiloguePortrait, playerBody, FaceType.Ganador);

            PlayFighterCustomOrDefaultVoice(playerBody, VoiceType.Outro);
        }

        private void StartContinueCountdown()
        {
            if (continueRoutine != null) StopCoroutine(continueRoutine);
            continueRoutine = StartCoroutine(ContinueCountdownRoutine());
        }

        private IEnumerator ContinueCountdownRoutine()
        {
            if (continuePanel == null) yield break;
            isContinueActive = true;
            continuePanel.transform.SetAsLastSibling();
            continuePanel.SetActive(true);
            Time.timeScale = 0f;

            string modeLabel = activeCampaign == CampaignType.Arcade
                ? $"ETAPA {currentStageIndex + 1} / 10"
                : $"CAPITULO {currentStageIndex + 1} / 5";
            continueTitleText.text = activeCampaign == CampaignType.Arcade ? "¿CONTINUAR ARCADE?" : "CAPITULO FALLIDO";
            continueSubText.text = $"CAISTE EN {modeLabel}\n¿Deseas volver a intentarlo?";

            for (int sec = 9; sec >= 0; sec--)
            {
                if (!isContinueActive) yield break;
                continueTimerText.text = sec.ToString();
                continueTimerText.color = sec <= 3 ? new Color(1f, 0.25f, 0.22f) : new Color(1f, 0.85f, 0.15f);
                yield return new WaitForSecondsRealtime(1.0f);
            }

            OnReturnToMenuClicked();
        }

        public void OnContinueRetryClicked()
        {
            isContinueActive = false;
            if (continuePanel != null) continuePanel.SetActive(false);
            if (activeCampaign == CampaignType.Arcade)
                StartCurrentArcadeStage();
            else if (activeCampaign == CampaignType.Story && currentStageIndex < storyChapters.Count)
                SkipStoryCutsceneAndFight();
            else
                OnReturnToMenuClicked();
        }

        public void OnReturnToMenuClicked()
        {
            isContinueActive = false;
            activeCampaign = CampaignType.None;
            FightAudioManager.Instance?.StopFighterVoice();
            if (continueRoutine != null) { StopCoroutine(continueRoutine); continueRoutine = null; }
            CloseAllOverlays();
            Time.timeScale = 0f;
            if (BattleUI.Instance != null)
            {
                BattleUI.Instance.ShowCharacterSelectMenu();
            }
        }

        // ==================== TEXTOS NARRATIVOS ====================

        private string GetStoryOpeningLine(FighterBodyType body)
        {
            switch (body)
            {
                case FighterBodyType.Gordo: return "Me prometieron un buffet libre para el ganador del torneo... ¡y nadie me quita mi comida!";
                case FighterBodyType.Flaco: return "Mi maestro me pidió probar el verdadero estilo del dragón frente al mundo entero.";
                case FighterBodyType.Musculoso: return "He ganado todos los campeonatos del barrio. Hoy vengo por la corona mundial.";
                case FighterBodyType.Mujer: return "Dicen que nadie aguanta mis patadas en las alturas. Vine a comprobarlo.";
                case FighterBodyType.Mujer2: return "Un antiguo desafío me trajo desde el bosque de bambú. Debo llegar a la final.";
                case FighterBodyType.DosCabezas: return "Protocolo de torneo iniciado. Objetivo: ganar y repartir confeti en la final.";
                case FighterBodyType.Playero: return "Me quedé sin bloqueador solar y entré al torneo para ganar unas vacaciones nuevas.";
                case FighterBodyType.Oficinista: return "Si gano esta copa, mañana presento mi renuncia con sello dorado y todo.";
                case FighterBodyType.Pijamero: return "Prometí volver a dormir en cuanto gane este torneo. ¡Hagámoslo rápido!";
                case FighterBodyType.Chef: return "Mi receta secreta fue desafiada por los mejores luchadores. ¡A encender los fogones!";
                default: return "¡Comienza mi camino hacia el título de Fight Face!";
            }
        }

        private string GetStoryEnding(FighterBodyType body, string name)
        {
            switch (body)
            {
                case FighterBodyType.Gordo: return $"{name} ganó la copa y abrió la pizzería más famosa de la ciudad. El cinturón ahora cuelga junto al horno.";
                case FighterBodyType.Flaco: return $"Con reflejos invencibles, {name} regresó al dojo como gran maestro. Cientos de alumnos hacen fila cada mañana.";
                case FighterBodyType.Musculoso: return $"{name} defendió su legado con puños de oro. Su estatua brilla hoy en la playa tropical al atardecer.";
                case FighterBodyType.Mujer: return $"Desde la azotea iluminada por neones, {name} celebra como la reina indiscutible del kickboxing.";
                case FighterBodyType.Mujer2: return $"El equilibrio y el honor triunfaron. {name} regresó al bosque de bambú bajo la luna llena como leyenda.";
                case FighterBodyType.DosCabezas: return $"Sistemas al 200% de felicidad. {name} fue nombrado campeón y organizó el mayor festival de confeti del planeta.";
                case FighterBodyType.Playero: return $"{name} invirtió el premio en una isla privada con piscina infinita y mil patitos inflables.";
                case FighterBodyType.Oficinista: return $"El lunes por la mañana, {name} dejó el trofeo sobre el escritorio del jefe y salió caminando hacia la libertad.";
                case FighterBodyType.Pijamero: return $"Sin cambiarse de pijama, {name} hizo historia y se fue directo a una merecida siesta de catorce horas.";
                case FighterBodyType.Chef: return $"La Cocina Infernal recibió cinco estrellas de oro. {name} sirve ahora el famoso Nocaut Flameado a sala llena.";
                default: return $"¡{name} conquistó cada capítulo y se convirtió en la leyenda eterna de Fight Face!";
            }
        }

        private void PlayFighterCustomOrDefaultVoice(FighterBodyType body, VoiceType type)
        {
            if (FightAudioManager.Instance == null) return;
            FightAudioManager.Instance.StopFighterVoice();
            int id = (int)body + 1;
            var prof = VoiceLoader.LoadProfileForFighter(id, FaceLoader.GetFighterDisplayName(body), 0);
            if (prof != null && prof.HasCustomVoice(type))
            {
                FightAudioManager.Instance.PlayFighterVoice(prof.GetVoice(type), 1.15f, 1.0f);
            }
            else if (type == VoiceType.Outro && prof != null && prof.HasCustomVoice(VoiceType.Victory))
            {
                FightAudioManager.Instance.PlayFighterVoice(prof.GetVoice(VoiceType.Victory), 1.15f, 1.0f);
            }
            else
            {
                FightAudioManager.Instance.PlayProceduralVoice(type, 0.85f, 1.0f);
            }
        }

        private void SetFacePortrait(Image img, FighterBodyType body, FaceType emotion)
        {
            if (img == null) return;
            int fId = (int)body + 1;
            var prof = FaceLoader.LoadProfileForFighter(fId, FaceLoader.GetFighterDisplayName(body), 0);
            Sprite sp = prof != null ? prof.GetSprite(emotion) : null;
            if (sp == null) sp = FaceLoader.LoadFighterThumbSprite(body);
            img.sprite = sp;
            img.color = sp != null ? Color.white : new Color(0.2f, 0.2f, 0.3f);
        }

        // ==================== HELPERS DE UI ====================

        private GameObject CreateBox(Transform parent, string name, Vector2 aMin, Vector2 aMax, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = aMin; rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var img = go.AddComponent<Image>();
            img.color = color;
            return go;
        }

        private Text CreateLabel(Transform parent, string name, string text, Vector2 aMin, Vector2 aMax, int size, FontStyle style, Color color, TextAnchor align)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = aMin; rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var txt = go.AddComponent<Text>();
            txt.text = text;
            txt.font = uiFont;
            txt.fontSize = size;
            txt.fontStyle = style;
            txt.alignment = align;
            txt.color = color;
            txt.raycastTarget = false;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            var outl = go.AddComponent<Outline>();
            outl.effectColor = new Color(0f, 0f, 0f, 0.85f);
            outl.effectDistance = new Vector2(1.5f, -1.5f);
            return txt;
        }

        private Button CreateButton(Transform parent, string name, string label, Vector2 aMin, Vector2 aMax, Color bgColor, int fontSize, UnityEngine.Events.UnityAction onClick)
        {
            var go = CreateBox(parent, name, aMin, aMax, bgColor);
            var btn = go.AddComponent<Button>();
            btn.onClick.AddListener(() =>
            {
                FightAudioManager.Instance?.PlayButtonConfirm();
                onClick?.Invoke();
            });
            CreateLabel(go.transform, "Text", label, Vector2.zero, Vector2.one, fontSize, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            return btn;
        }
    }
}
