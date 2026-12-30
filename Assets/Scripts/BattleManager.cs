using System.Collections;
using UnityEngine;

namespace FightFace
{
    /// <summary>
    /// Gestiona las reglas del combate, temporizador, rondas y condiciones de victoria.
    /// </summary>
    public class BattleManager : MonoBehaviour
    {
        public static BattleManager Instance { get; private set; }

        [Header("Luchadores")]
        public FighterController player1;
        public FighterController player2;

        [Header("Posiciones de Inicio")]
        public Vector3 p1SpawnPos = new Vector3(-3.5f, -2.90f, 0);
        public Vector3 p2SpawnPos = new Vector3(3.5f, -2.90f, 0);

        [Header("Configuración")]
        public int roundTimeSeconds = 99;
        public bool isP2ControlledByAI = true;
        public bool startInSelectMenu = true;
        public bool isTrainingMode = false;
        public FighterBodyType p1BodyType = FighterBodyType.Musculoso;
        public FighterBodyType p2BodyType = FighterBodyType.Gordo;

        [Header("Escenario")]
        public StageType selectedStage = StageType.Auto;
        public SpriteRenderer stageBackdropRenderer;
        public float cpuDifficultyMultiplier = 1.0f;

        [Header("Reglas Street Fighter II (Mejor de 3 Rondas)")]
        public int p1RoundsWon = 0;
        public int p2RoundsWon = 0;
        public int currentRound = 1;
        public const int RoundsToWin = 2; // 2 rondas ganadas para proclamarse campeón

        public float currentRoundTime;
        public bool isMatchActive = false;

        public bool IsMatchActive => isMatchActive;
        public float CurrentRoundTime => currentRoundTime;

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
        }

        private void Start()
        {
            StartCoroutine(MatchStartRoutine());
        }

        private void Update()
        {
            if (isTrainingMode && isMatchActive)
            {
                if (FightInput.GetTrainingReset())
                {
                    ResetTrainingPositions();
                }
            }
        }

        public void ApplyStage(StageType stage)
        {
            selectedStage = stage;
            if (stageBackdropRenderer == null)
            {
                GameObject bgObj = GameObject.Find("Backdrop");
                if (bgObj != null) stageBackdropRenderer = bgObj.GetComponent<SpriteRenderer>();
            }

            if (stageBackdropRenderer != null)
            {
                Sprite sp = FaceLoader.LoadStageSprite(stage, p2BodyType);
                if (sp != null)
                {
                    stageBackdropRenderer.sprite = sp;
                    float worldW = sp.rect.width / sp.pixelsPerUnit;
                    float scale = 22.0f / worldW;
                    stageBackdropRenderer.transform.localScale = new Vector3(scale, scale, 1f);
                }
            }

            if (StageAtmosphereController.Instance != null)
            {
                StageAtmosphereController.Instance.ApplyAtmosphereForStage(stage, p2BodyType);
            }
        }

        private IEnumerator MatchStartRoutine()
        {
            isMatchActive = false;

            // Esperar que los componentes terminen inicialización
            yield return new WaitForSeconds(0.2f);

            ApplyFighterSetup(p1BodyType, p2BodyType, isP2ControlledByAI);

            if (startInSelectMenu && BattleUI.Instance != null && BattleUI.Instance.characterSelectPanel != null)
            {
                BattleUI.Instance.ShowCharacterSelectMenu();
            }
            else
            {
                RestartMatch();
            }
        }

        public void StartFightWithCharacters(FighterBodyType p1Body, FighterBodyType p2Body, bool p2AI, bool training = false, StageType stage = StageType.Auto)
        {
            if (TournamentManager.Instance != null)
            {
                TournamentManager.Instance.isTournamentModeActive = false;
            }
            if (CampaignManager.Instance != null)
            {
                CampaignManager.Instance.CancelCampaign();
            }

            p1BodyType = p1Body;
            p2BodyType = p2Body;
            isTrainingMode = training;
            isP2ControlledByAI = isTrainingMode ? false : p2AI;
            selectedStage = stage;
            cpuDifficultyMultiplier = 1.0f;

            ApplyFighterSetup(p1Body, p2Body, isP2ControlledByAI);

            if (BattleUI.Instance != null)
            {
                BattleUI.Instance.HideCharacterSelectMenu();
                BattleUI.Instance.SetHudModeBadge(training ? "ENTRENAMIENTO" : (p2AI ? "VERSUS CPU" : "VERSUS 2P"));
                if (!training)
                {
                    if (isP2ControlledByAI)
                    {
                        BattleUI.Instance.ShowBanner("1P: WASD / JOYSTICK  vs  RIVAL: CPU (IA)", 2.0f);
                    }
                    else
                    {
                        string padNote = FightInput.IsGamepad1AssignedToP2 ? " (Mando 1 en 2P)" : "";
                        BattleUI.Instance.ShowBanner("1P: WASD + [F][G][R][T]\n2P: FLECHAS + [L][K][P][O]" + padNote, 2.8f);
                    }
                }
            }

            if (NetworkLobbyUI.Instance != null && NetworkLobbyUI.Instance.IsLobbyOpen())
            {
                NetworkLobbyUI.Instance.CloseLobby();
            }

            RestartMatch();
        }

        public void StartCampaignFight(FighterBodyType p1Body, FighterBodyType p2Body, StageType stage, float cpuMult, string hudLabel)
        {
            if (TournamentManager.Instance != null)
            {
                TournamentManager.Instance.isTournamentModeActive = false;
            }

            p1BodyType = p1Body;
            p2BodyType = p2Body;
            isTrainingMode = false;
            isP2ControlledByAI = true;
            selectedStage = stage;
            cpuDifficultyMultiplier = Mathf.Clamp(cpuMult, 0.8f, 1.3f);

            ApplyFighterSetup(p1Body, p2Body, true);

            if (BattleUI.Instance != null)
            {
                BattleUI.Instance.HideCharacterSelectMenu();
                BattleUI.Instance.SetHudModeBadge(hudLabel);
            }

            RestartMatch();
        }

        private void ApplyArchetypeStats(FighterController fc, FighterBodyType body, float mult)
        {
            if (fc == null) return;
            float f = 1.0f, v = 1.0f, d = 1.0f;
            switch (body)
            {
                case FighterBodyType.Gordo: f = 1.12f; v = 0.88f; d = 1.14f; break;
                case FighterBodyType.Flaco: f = 0.90f; v = 1.14f; d = 0.88f; break;
                case FighterBodyType.Musculoso: f = 1.12f; v = 0.98f; d = 1.06f; break;
                case FighterBodyType.Mujer: f = 0.95f; v = 1.10f; d = 0.94f; break;
                case FighterBodyType.Mujer2: f = 0.98f; v = 1.12f; d = 0.96f; break;
                case FighterBodyType.DosCabezas: f = 1.08f; v = 0.94f; d = 1.04f; break;
                case FighterBodyType.Playero: f = 1.00f; v = 1.04f; d = 1.00f; break;
                case FighterBodyType.Oficinista: f = 1.08f; v = 1.02f; d = 0.96f; break;
                case FighterBodyType.Pijamero: f = 0.94f; v = 1.08f; d = 1.06f; break;
                case FighterBodyType.Chef: f = 1.06f; v = 1.04f; d = 0.98f; break;
            }
            fc.statFuerza = Mathf.Clamp(f * mult, 0.75f, 1.45f);
            fc.statVelocidad = Mathf.Clamp(v * Mathf.Lerp(1f, mult, 0.5f), 0.75f, 1.35f);
            fc.statDefensa = Mathf.Clamp(d * mult, 0.75f, 1.35f);
        }

        public void ApplyFighterSetup(FighterBodyType p1Body, FighterBodyType p2Body, bool p2AI)
        {
            p1BodyType = p1Body;
            p2BodyType = p2Body;
            isP2ControlledByAI = isTrainingMode ? false : p2AI;

            ApplyStage(selectedStage);

            if (player1 != null)
            {
                player1.fighterName = FaceLoader.GetFighterDisplayName(p1Body);
                if (player1.bodyController != null)
                {
                    player1.bodyController.SetClassicBody(p1Body);
                }
                // Jugador 1 carga el perfil del personaje seleccionado
                int p1Id = (int)p1Body + 1;
                FaceProfile p1Profile = FaceLoader.LoadProfileForFighter(p1Id, player1.fighterName, 0);
                if (player1.faceController != null)
                {
                    if (player1.bodyController != null && player1.bodyController.neckPoint != null)
                    {
                        player1.faceController.transform.SetParent(player1.bodyController.neckPoint, false);
                        player1.faceController.transform.localPosition = Vector3.zero;
                        player1.faceController.transform.localScale = Vector3.one;
                    }
                    player1.faceController.SetProfile(p1Profile);
                }

                if (p1Body == FighterBodyType.DosCabezas)
                {
                    if (player1.faceControllerRight == null)
                    {
                        GameObject rightHead = new GameObject("P1_Head_Right");
                        player1.faceControllerRight = rightHead.AddComponent<DynamicFaceController>();
                        var sr = rightHead.GetComponent<SpriteRenderer>();
                        sr.sortingOrder = 12;
                    }
                    if (player1.bodyController != null && player1.bodyController.neckPointRight != null)
                    {
                        player1.faceControllerRight.transform.SetParent(player1.bodyController.neckPointRight, false);
                        player1.faceControllerRight.transform.localPosition = Vector3.zero;
                        player1.faceControllerRight.transform.localScale = Vector3.one;
                    }
                    FaceProfile p1Head2 = FaceLoader.LoadProfileForFighter(p1Id, "Cabeza 2", 1);
                    player1.faceControllerRight.SetProfile(p1Head2);
                    player1.voiceProfileHead2 = VoiceLoader.LoadProfileForFighter(p1Id, "Cabeza 2", 1);
                }
                else if (player1.faceControllerRight != null)
                {
                    Destroy(player1.faceControllerRight.gameObject);
                    player1.faceControllerRight = null;
                    player1.voiceProfileHead2 = null;
                }

                player1.voiceProfile = VoiceLoader.LoadProfileForFighter(p1Id, player1.fighterName, 0);
                ApplyArchetypeStats(player1, p1Body, 1.0f);
            }

            if (player2 != null)
            {
                player2.isTrainingDummy = isTrainingMode;
                player2.isAI = isTrainingMode ? false : p2AI;
                player2.fighterName = isTrainingMode 
                    ? "DUMMY: " + FaceLoader.GetFighterDisplayName(p2Body)
                    : FaceLoader.GetFighterDisplayName(p2Body);

                if (player2.bodyController != null)
                {
                    player2.bodyController.SetClassicBody(p2Body);
                }
                // Jugador 2 carga el perfil del personaje seleccionado
                int p2Id = (int)p2Body + 1;
                FaceProfile p2Profile = FaceLoader.LoadProfileForFighter(p2Id, player2.fighterName, 0);
                if (player2.faceController != null)
                {
                    if (player2.bodyController != null && player2.bodyController.neckPoint != null)
                    {
                        player2.faceController.transform.SetParent(player2.bodyController.neckPoint, false);
                        player2.faceController.transform.localPosition = Vector3.zero;
                        player2.faceController.transform.localScale = Vector3.one;
                    }
                    player2.faceController.SetProfile(p2Profile);
                }

                if (p2Body == FighterBodyType.DosCabezas)
                {
                    if (player2.faceControllerRight == null)
                    {
                        GameObject rightHead = new GameObject("P2_Head_Right");
                        player2.faceControllerRight = rightHead.AddComponent<DynamicFaceController>();
                        var sr = rightHead.GetComponent<SpriteRenderer>();
                        sr.sortingOrder = 12;
                    }
                    if (player2.bodyController != null && player2.bodyController.neckPointRight != null)
                    {
                        player2.faceControllerRight.transform.SetParent(player2.bodyController.neckPointRight, false);
                        player2.faceControllerRight.transform.localPosition = Vector3.zero;
                        player2.faceControllerRight.transform.localScale = Vector3.one;
                    }
                    FaceProfile p2Head2 = FaceLoader.LoadProfileForFighter(p2Id, "Cabeza 2", 1);
                    player2.faceControllerRight.SetProfile(p2Head2);
                    player2.voiceProfileHead2 = VoiceLoader.LoadProfileForFighter(p2Id, "Cabeza 2", 1);
                }
                else if (player2.faceControllerRight != null)
                {
                    Destroy(player2.faceControllerRight.gameObject);
                    player2.faceControllerRight = null;
                    player2.voiceProfileHead2 = null;
                }

                player2.voiceProfile = VoiceLoader.LoadProfileForFighter(p2Id, player2.fighterName, 0);
                ApplyArchetypeStats(player2, p2Body, (player2.isAI ? cpuDifficultyMultiplier : 1.0f));
            }

            if (BattleUI.Instance != null)
            {
                if (BattleUI.Instance.p1NameText != null && player1 != null)
                    BattleUI.Instance.p1NameText.text = "P1: " + player1.fighterName;
                if (BattleUI.Instance.p2NameText != null && player2 != null)
                    BattleUI.Instance.p2NameText.text = (isTrainingMode ? "DUMMY: " : (p2AI ? "CPU: " : "P2: ")) + player2.fighterName;
                BattleUI.Instance.RefreshFacePortraits();
            }
        }

        public void RestartMatch()
        {
            Time.timeScale = 1.0f;
            currentRoundTime = roundTimeSeconds;
            p1RoundsWon = 0;
            p2RoundsWon = 0;
            currentRound = 1;
            StartRound(1);
        }

        public void StartRound(int roundNum)
        {
            StopCoroutine("RoundIntroRoutine");
            StopCoroutine("RoundTimerRoutine");
            StartCoroutine(RoundIntroRoutine(roundNum));
        }

        private IEnumerator RoundIntroRoutine(int roundNum)
        {
            Time.timeScale = 1.0f;
            isMatchActive = false; // Bloquea ataques durante el anuncio de la ronda

            // Recargar perfiles frescos de disco por si el usuario actualizó fotos con webcam
            ApplyFighterSetup(p1BodyType, p2BodyType, isP2ControlledByAI);

            if (player1 != null)
            {
                player1.playerId = 1;
                player1.ResetFighter(p1SpawnPos);
                player1.isAlive = true;
                player1.estaEnStun = false;
                player1.isFullStunned = false;
                if (player2 != null) player1.opponent = player2.transform;
            }

            if (player2 != null)
            {
                player2.playerId = 2;
                player2.isTrainingDummy = isTrainingMode;
                player2.isAI = isTrainingMode ? false : isP2ControlledByAI;
                player2.ResetFighter(p2SpawnPos);
                player2.isAlive = true;
                if (player1 != null) player2.opponent = player1.transform;
            }

            if (DynamicFightCamera.Instance != null)
            {
                DynamicFightCamera.Instance.ResetCamera();
            }

            if (BattleUI.Instance != null)
            {
                if (BattleUI.Instance.winnerModalPanel != null)
                    BattleUI.Instance.winnerModalPanel.SetActive(false);

                BattleUI.Instance.UpdateHealth(1, 100, 100);
                BattleUI.Instance.UpdateHealth(2, 100, 100);
                BattleUI.Instance.UpdateStun(1, 0, 100);
                BattleUI.Instance.UpdateStun(2, 0, 100);
                BattleUI.Instance.UpdateRoundWins(p1RoundsWon, p2RoundsWon);

                if (isTrainingMode)
                {
                    BattleUI.Instance.SetTrainingModeUI(true);
                    BattleUI.Instance.UpdateTimerString("∞");
                    BattleUI.Instance.ShowBanner("🥋 MODO ENTRENAMIENTO\n[F1 / RETROCESO] REINICIAR POSICIÓN\n[M / ESC] SALIR AL MENÚ", 2.2f);
                    isMatchActive = true;
                    Time.timeScale = 1.0f;
                    StartCoroutine(RoundTimerRoutine());
                    yield break;
                }
                else
                {
                    BattleUI.Instance.SetTrainingModeUI(false);
                    BattleUI.Instance.UpdateTimer(roundTimeSeconds);

                    // Presentación por voz grabada de ambos luchadores antes de empezar la pelea (solo Round 1)
                    if (roundNum == 1)
                    {
                        yield return StartCoroutine(PlayFighterIntroductionRoutine(player1, p1BodyType, p1SpawnPos, "PRESENTACION J1", FaceType.Ganador));
                        yield return StartCoroutine(PlayFighterIntroductionRoutine(player2, p2BodyType, p2SpawnPos, isP2ControlledByAI ? "PRESENTACION RIVAL" : "PRESENTACION J2", FaceType.Enojo));
                    }

                    string roundMsg = (roundNum == 1) ? "ROUND 1" : (roundNum == 2 ? "ROUND 2" : "FINAL ROUND");
                    BattleUI.Instance.ShowBanner(roundMsg, 1.1f);
                }
            }

            yield return new WaitForSeconds(1.1f);

            if (BattleUI.Instance != null)
            {
                BattleUI.Instance.ShowBanner("¡FIGHT!", 0.9f);
            }

            if (FightAudioManager.Instance != null)
            {
                FightAudioManager.Instance.PlayRoundBell();
            }

            yield return new WaitForSeconds(0.35f);

            isMatchActive = true;
            currentRoundTime = roundTimeSeconds;
            StartCoroutine(RoundTimerRoutine());
        }

        public void ResetTrainingPositions()
        {
            if (player1 != null)
            {
                player1.playerId = 1;
                player1.ResetFighter(p1SpawnPos);
                player1.isAlive = true;
                player1.estaEnStun = false;
                player1.isFullStunned = false;
                if (player2 != null) player1.opponent = player2.transform;
            }
            if (player2 != null)
            {
                player2.playerId = 2;
                player2.isTrainingDummy = true;
                player2.isAI = false;
                player2.ResetFighter(p2SpawnPos);
                player2.isAlive = true;
                if (player1 != null) player2.opponent = player1.transform;
            }
            if (DynamicFightCamera.Instance != null)
            {
                DynamicFightCamera.Instance.ResetCamera();
            }
            if (BattleUI.Instance != null)
            {
                BattleUI.Instance.UpdateHealth(1, 100, 100);
                BattleUI.Instance.UpdateHealth(2, 100, 100);
                BattleUI.Instance.ResetTrainingComboFeedback();
                BattleUI.Instance.ShowBanner("POSICIÓN REINICIADA", 0.7f);
            }
            isMatchActive = true;
            Time.timeScale = 1.0f;
        }

        private IEnumerator PlayFighterIntroductionRoutine(FighterController fc, FighterBodyType bodyType, Vector3 spawnPos, string header, FaceType face)
        {
            if (fc == null) yield break;

            if (fc.faceController != null) fc.faceController.SetFace(face);
            if (fc.faceControllerRight != null) fc.faceControllerRight.SetFace(face);
            if (fc.bodyController != null) fc.bodyController.PlayVictoryAnimation();

            bool hasVoice = fc.HasRecordedVoice(VoiceType.Intro);
            float duration = hasVoice ? Mathf.Clamp(fc.GetSpeechDuration(VoiceType.Intro) + 0.4f, 1.8f, 6.5f) : 1.55f;
            string tag = hasVoice ? "[VOZ GRABADA]" : "[INTRO ARCADE]";
            string quote = FaceLoader.GetFighterIntroQuote(bodyType);

            if (BattleUI.Instance != null)
            {
                BattleUI.Instance.ShowBanner($"{header}: {fc.fighterName.ToUpper()} {tag}\n\"{quote}\"", duration);
            }

            fc.PlayVoice(VoiceType.Intro, 1.15f);

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                if (elapsed > 0.55f && FightInput.GetConfirm())
                {
                    FightAudioManager.Instance?.StopFighterVoice();
                    break;
                }
                yield return null;
            }

            fc.ResetFighter(spawnPos);
        }

        private IEnumerator RoundTimerRoutine()
        {
            if (isTrainingMode)
            {
                while (isMatchActive && isTrainingMode)
                {
                    if (BattleUI.Instance != null)
                    {
                        BattleUI.Instance.UpdateTimerString("∞");
                    }
                    yield return new WaitForSeconds(1f);
                }
                yield break;
            }

            while (isMatchActive && currentRoundTime > 0)
            {
                yield return new WaitForSeconds(1f);
                currentRoundTime--;

                if (BattleUI.Instance != null)
                {
                    BattleUI.Instance.UpdateTimer(Mathf.CeilToInt(currentRoundTime));
                }

                if (currentRoundTime <= 0)
                {
                    OnTimeOver();
                }
            }
        }

        public void OnFighterKODefeated(FighterController defeated)
        {
            if (!isMatchActive || isTrainingMode) return;
            isMatchActive = false;
            StopCoroutine("RoundTimerRoutine");

            FighterController winner = (defeated == player1) ? player2 : player1;
            string winnerName = winner != null ? winner.fighterName : "¡Ganador!";

            Debug.Log($"[BattleManager] ¡K.O. en Ronda {currentRound}! Ganador de la ronda: {winnerName}");

            if (FightAudioManager.Instance != null)
            {
                FightAudioManager.Instance.PlayKO();
            }

            // Hitstop / Cámara lenta dramática de K.O.
            StartCoroutine(KOSlowMotionRoutine(0.35f));

            if (defeated != null)
            {
                if (defeated.faceController != null) defeated.faceController.SetFace(FaceType.KO);
                if (defeated.faceControllerRight != null) defeated.faceControllerRight.SetFace(FaceType.KO);
            }

            int nextP1Wins = p1RoundsWon + (winner == player1 ? 1 : 0);
            int nextP2Wins = p2RoundsWon + (winner == player2 ? 1 : 0);
            bool isMatchFinal = (nextP1Wins >= RoundsToWin || nextP2Wins >= RoundsToWin);

            if (winner != null)
            {
                winner.TriggerVictory(isMatchFinal);
            }

            if (BattleUI.Instance != null)
            {
                BattleUI.Instance.ShowBanner("¡K.O.!", 2.0f);
            }

            // Anotar ronda ganada
            p1RoundsWon = nextP1Wins;
            p2RoundsWon = nextP2Wins;

            if (BattleUI.Instance != null)
            {
                BattleUI.Instance.UpdateRoundWins(p1RoundsWon, p2RoundsWon);
            }

            // Comprobar si se ha alcanzado la victoria del combate (Mejor de 3)
            if (isMatchFinal)
            {
                StartCoroutine(ShowWinnerScreenDelayed(winner, defeated, 1.2f));
            }
            else
            {
                // Siguiente ronda (Round 2 o Final Round)
                StartCoroutine(NextRoundDelayed(2.2f));
            }
        }

        private IEnumerator NextRoundDelayed(float delay)
        {
            yield return new WaitForSeconds(delay);
            currentRound++;
            StartRound(currentRound);
        }

        private IEnumerator KOSlowMotionRoutine(float realSeconds)
        {
            Time.timeScale = 0.25f;
            yield return new WaitForSecondsRealtime(realSeconds);
            Time.timeScale = 1.0f;
        }

        private IEnumerator ShowWinnerScreenDelayed(FighterController winner, FighterController loser, float delay)
        {
            yield return new WaitForSeconds(delay);

            if (winner != null)
            {
                FighterBodyType winBody = (winner == player1) ? p1BodyType : p2BodyType;
                bool hasOutro = winner.HasRecordedVoice(VoiceType.Outro);
                float outroDur = hasOutro ? Mathf.Clamp(winner.GetSpeechDuration(VoiceType.Outro), 1.6f, 6.0f) : 1.6f;
                string tag = hasOutro ? "[VOZ FINAL]" : "[VICTORIA]";
                string quote = FaceLoader.GetFighterOutroQuote(winBody);

                if (BattleUI.Instance != null)
                {
                    BattleUI.Instance.ShowBanner($"VICTORIA DE {winner.fighterName.ToUpper()} {tag}\n\"{quote}\"", outroDur);
                }

                float waitTime = Mathf.Max(0.8f, outroDur - 0.4f);
                float elapsed = 0f;
                while (elapsed < waitTime)
                {
                    elapsed += Time.deltaTime;
                    if (elapsed > 0.65f && FightInput.GetConfirm()) break;
                    yield return null;
                }
            }

            if (CampaignManager.Instance != null && CampaignManager.Instance.IsCampaignActive)
            {
                CampaignManager.Instance.OnMatchCompleted(winner == player1, winner, loser);
                yield break;
            }

            if (TournamentManager.Instance != null && TournamentManager.Instance.isTournamentModeActive)
            {
                TournamentManager.Instance.OnMatchWonBy(winner);
                yield break;
            }

            if (BattleUI.Instance != null)
            {
                BattleUI.Instance.ShowWinnerScreen(winner, loser);
                // La pantalla de victoria se mantiene abierta indefinidamente hasta que el usuario decida [Revancha] o [Elegir luchador]
            }
        }

        private void OnTimeOver()
        {
            if (!isMatchActive) return;
            isMatchActive = false;
            StopCoroutine("RoundTimerRoutine");

            FighterController winner = null;
            FighterController loser = null;

            if (player1 != null && player2 != null)
            {
                if (player1.currentHealth > player2.currentHealth)
                {
                    winner = player1;
                    loser = player2;
                }
                else if (player2.currentHealth > player1.currentHealth)
                {
                    winner = player2;
                    loser = player1;
                }
                else
                {
                    // Empate por tiempo: P1 gana por desempate de iniciativa
                    winner = player1;
                    loser = player2;
                }
            }

            int nextP1Wins = p1RoundsWon + (winner == player1 ? 1 : 0);
            int nextP2Wins = p2RoundsWon + (winner == player2 ? 1 : 0);
            bool isMatchFinal = (nextP1Wins >= RoundsToWin || nextP2Wins >= RoundsToWin);

            if (winner != null) winner.TriggerVictory(isMatchFinal);
            if (loser != null && winner != loser)
            {
                if (loser.faceController != null) loser.faceController.SetFace(FaceType.KO);
                if (loser.faceControllerRight != null) loser.faceControllerRight.SetFace(FaceType.KO);
            }

            if (BattleUI.Instance != null)
            {
                BattleUI.Instance.ShowBanner("¡TIME OVER!", 2.0f);
            }

            p1RoundsWon = nextP1Wins;
            p2RoundsWon = nextP2Wins;

            if (BattleUI.Instance != null)
            {
                BattleUI.Instance.UpdateRoundWins(p1RoundsWon, p2RoundsWon);
            }

            if (isMatchFinal)
            {
                StartCoroutine(ShowWinnerScreenDelayed(winner, loser, 1.2f));
            }
            else
            {
                StartCoroutine(NextRoundDelayed(2.2f));
            }
        }

        public void ToggleP2AI()
        {
            isP2ControlledByAI = !isP2ControlledByAI;
            if (player2 != null)
            {
                player2.isAI = isP2ControlledByAI;
            }
            Debug.Log($"[BattleManager] Jugador 2 IA: {isP2ControlledByAI}");
        }
    }
}
