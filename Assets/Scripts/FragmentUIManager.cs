using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FragmentRPG
{
    /// <summary>
    /// 넓어진 거점 '기억 수리점 대공방' 및 3대 스테이지(Ep.1 시계탑 대광장, Ep.2 달빛 화실 대정원, Ep.3 별빛 기억 대성소)의
    /// 공간 전환, 카메라 바운드 설정, 인벤토리, 3대 퍼즐 체인을 관리하는 UI 매니저.
    /// </summary>
    public class FragmentUIManager : MonoBehaviour
    {
        public static FragmentUIManager Instance { get; private set; }

        public const string SpaceRepairShop = "SPACE_REPAIR_SHOP";
        public const string SpaceMemoryMap = "SPACE_STAGE_1"; // 하위 호환
        public const string SpaceStage1 = "SPACE_STAGE_1";
        public const string SpaceStage2 = "SPACE_STAGE_2";
        public const string SpaceStage3 = "SPACE_STAGE_3";

        [Header("UI References")]
        [SerializeField] private Text headerTitleText;
        [SerializeField] private Text inventoryStatusText;
        [SerializeField] private Text promptText;
        [SerializeField] private GameObject dialogPanel;
        [SerializeField] private Text dialogSpeakerText;
        [SerializeField] private Text dialogBodyText;
        [SerializeField] private GameObject slotChoicePanel;
        [SerializeField] private Text slotChoiceTitleText;
        [SerializeField] private Text slotChoiceDescText;
        [SerializeField] private Text slotChoiceResultText;
        [SerializeField] private Transform slotChoiceButtonContainer;

        [Header("Title / Ending / Fade Transition UI")]
        [SerializeField] private GameObject titlePanel;
        [SerializeField] private GameObject endingPanel;
        [SerializeField] private Image fadeOverlayImage;

        [Header("Space & Stage Roots")]
        [SerializeField] private GameObject repairShopRoot;
        [SerializeField] private GameObject stage1Root;
        [SerializeField] private GameObject stage2Root;
        [SerializeField] private GameObject stage3Root;
        [SerializeField] private GameObject pastMemoryStage1;
        [SerializeField] private GameObject pastMemoryStage2;
        [SerializeField] private GameObject pastMemoryStage3;
        [SerializeField] private SpriteRenderer mainFloorRenderer;

        private string currentSpaceId = SpaceRepairShop;
        private InteractableObject activeBlankSlot;
        private Coroutine typewriterCoroutine;
        private Coroutine fadeCoroutine;

        private readonly List<string> submittedOrderList = new List<string>();
        private readonly List<string> submittedOrderLabels = new List<string>();
        private string selectedStatementId = "";
        private string selectedEvidenceId = "";

        // Ep.1 탁자 위 악보 퍼즐 팝업 상태 (1마디, 2마디, 3마디 복원 여부 + 현재 선택한 악보 조각)
        private readonly bool[] ep1MeasureFilled = new bool[3];
        private string selectedEp1PieceId = "";

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnEnable()
        {
            InteractableObject.OnDialogPrinted += HandleDialogPrinted;
            InteractableObject.OnClueCollected += HandleClueCollected;
            InteractableObject.OnBlankSlotInteracted += HandleBlankSlotInteracted;
            InteractableObject.OnPortalTriggered += HandlePortalTriggered;
            InteractableObject.OnMusicSheetTableOpened += HandleMusicSheetTableOpened;
        }

        private void OnDisable()
        {
            InteractableObject.OnDialogPrinted -= HandleDialogPrinted;
            InteractableObject.OnClueCollected -= HandleClueCollected;
            InteractableObject.OnBlankSlotInteracted -= HandleBlankSlotInteracted;
            InteractableObject.OnPortalTriggered -= HandlePortalTriggered;
            InteractableObject.OnMusicSheetTableOpened -= HandleMusicSheetTableOpened;
        }

        private void Start()
        {
            if (InteractionManager.Instance != null)
            {
                InteractionManager.Instance.OnTargetChanged += HandleTargetChanged;
            }

            if (PuzzleManager.Instance != null)
            {
                PuzzleManager.Instance.OnSlotPlacementAttempted += HandleSlotPlacementAttempted;
                PuzzleManager.Instance.OnStageMemoryMapCompleted += HandleStageMemoryMapCompleted;
                PuzzleManager.Instance.OnPuzzleOpened += HandleFinalPuzzleOpened;
                PuzzleManager.Instance.OnEpisodeFullyRepaired += HandleEpisodeFullyRepaired;
            }

            if (StorySaveManager.Instance != null)
            {
                StorySaveManager.Instance.ResetSaveData();
            }

            if (pastMemoryStage1 != null) pastMemoryStage1.SetActive(false);
            if (pastMemoryStage2 != null) pastMemoryStage2.SetActive(false);
            if (pastMemoryStage3 != null) pastMemoryStage3.SetActive(false);

            // 맵 전체에서 비어진 배경 3곳을 랜덤 위치에 배치
            RandomizeAllStageBlankSlots();

            SwitchSpace(SpaceRepairShop);

            // 게임 시작 시 감성 타이틀 화면 표시
            ShowTitleScreen();
        }

        public void BindTitleEndingAndFade(GameObject titleObj, GameObject endingObj, Image fadeImg)
        {
            titlePanel = titleObj;
            endingPanel = endingObj;
            fadeOverlayImage = fadeImg;
        }

        public void ShowTitleScreen()
        {
            if (titlePanel != null) titlePanel.SetActive(true);
            if (endingPanel != null) endingPanel.SetActive(false);

            PlayerController player = FindFirstObjectByType<PlayerController>();
            if (player != null) player.IsMovementLocked = true;
        }

        public void StartNewGameFromTitle()
        {
            if (SoundManager.Instance != null) SoundManager.Instance.PlayPortal();
            FadeAndExecute(() =>
            {
                if (titlePanel != null) titlePanel.SetActive(false);
                if (endingPanel != null) endingPanel.SetActive(false);
                ResetPuzzleMap();
            });
        }

        public void ContinueGameFromTitle()
        {
            if (SoundManager.Instance != null) SoundManager.Instance.PlayPortal();
            FadeAndExecute(() =>
            {
                if (titlePanel != null) titlePanel.SetActive(false);
                if (endingPanel != null) endingPanel.SetActive(false);
                if (StorySaveManager.Instance != null) StorySaveManager.Instance.LoadGame();
                SwitchSpace(SpaceRepairShop);
            });
        }

        public void ShowEndingCredits()
        {
            if (SoundManager.Instance != null) SoundManager.Instance.PlayPuzzleSuccess();
            FadeAndExecute(() =>
            {
                if (slotChoicePanel != null) slotChoicePanel.SetActive(false);
                if (endingPanel != null) endingPanel.SetActive(true);
                PlayerController player = FindFirstObjectByType<PlayerController>();
                if (player != null) player.IsMovementLocked = true;
            });
        }

        public void CloseEndingToShop()
        {
            if (SoundManager.Instance != null) SoundManager.Instance.PlayButtonClick();
            FadeAndExecute(() =>
            {
                if (endingPanel != null) endingPanel.SetActive(false);
                SwitchSpace(SpaceRepairShop);
            });
        }

        public void QuitGame()
        {
            if (SoundManager.Instance != null) SoundManager.Instance.PlayButtonClick();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void FadeAndExecute(Action midAction)
        {
            if (fadeOverlayImage == null)
            {
                midAction?.Invoke();
                return;
            }
            if (fadeCoroutine != null) StopCoroutine(fadeCoroutine);
            fadeCoroutine = StartCoroutine(FadeRoutine(midAction));
        }

        private IEnumerator FadeRoutine(Action midAction)
        {
            fadeOverlayImage.gameObject.SetActive(true);
            fadeOverlayImage.raycastTarget = true;

            float duration = 0.28f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float a = Mathf.Clamp01(elapsed / duration);
                fadeOverlayImage.color = new Color(0.03f, 0.04f, 0.08f, a);
                yield return null;
            }

            midAction?.Invoke();
            yield return new WaitForSecondsRealtime(0.08f);

            elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float a = 1f - Mathf.Clamp01(elapsed / duration);
                fadeOverlayImage.color = new Color(0.03f, 0.04f, 0.08f, a);
                yield return null;
            }

            fadeOverlayImage.color = new Color(0.03f, 0.04f, 0.08f, 0f);
            fadeOverlayImage.raycastTarget = false;
            fadeOverlayImage.gameObject.SetActive(false);
            fadeCoroutine = null;
        }

        private void ShowDialogWithTypewriter(string speaker, string fullBody)
        {
            if (typewriterCoroutine != null)
            {
                StopCoroutine(typewriterCoroutine);
                typewriterCoroutine = null;
            }

            if (dialogPanel != null) dialogPanel.SetActive(true);
            if (dialogSpeakerText != null) dialogSpeakerText.text = speaker;
            if (dialogBodyText == null) return;

            if (typewriterCoroutine != null) StopCoroutine(typewriterCoroutine);
            typewriterCoroutine = StartCoroutine(TypewriterRoutine(fullBody));
        }

        private IEnumerator TypewriterRoutine(string fullText)
        {
            dialogBodyText.text = "";
            int charIndex = 0;
            foreach (char ch in fullText)
            {
                dialogBodyText.text += ch;
                charIndex++;
                if (charIndex % 3 == 0 && !char.IsWhiteSpace(ch) && SoundManager.Instance != null)
                {
                    SoundManager.Instance.PlayTypeTick();
                }
                yield return new WaitForSecondsRealtime(0.018f);
            }
            typewriterCoroutine = null;
        }

        /// <summary>
        /// Ep.1 집 거실에 흩어진 6장의 악보 종이 중 매 판 랜덤으로 3장에 진짜 악보 조각(1, 2, 3)을 배치하고,
        /// 나머지 3장은 빈 연습지(꽝)로 설정합니다.
        /// </summary>
        public void RandomizeAllStageBlankSlots()
        {
            ep1MeasureFilled[0] = false;
            ep1MeasureFilled[1] = false;
            ep1MeasureFilled[2] = false;
            selectedEp1PieceId = "";

            if (stage1Root == null) return;
            Transform clueParent = stage1Root.transform.Find("ClueFragments");
            if (clueParent == null) return;

            List<InteractableObject> papers = new List<InteractableObject>();
            foreach (Transform child in clueParent)
            {
                InteractableObject io = child.GetComponent<InteractableObject>();
                if (io != null) papers.Add(io);
            }

            if (papers.Count < 3) return;

            // Fisher-Yates 셔플
            for (int i = papers.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                InteractableObject tmp = papers[i];
                papers[i] = papers[j];
                papers[j] = tmp;
            }

            papers[0].ConfigureAsSheetPaper(false, "EP1_FRAG_01", "악보조각 1", "거실에서 악보조각 1을 찾았습니다. 탁자 위 악보를 클릭해 끼워 맞추세요.");
            papers[1].ConfigureAsSheetPaper(false, "EP1_FRAG_02", "악보조각 2", "거실에서 악보조각 2를 찾았습니다. 탁자 위 악보를 클릭해 끼워 맞추세요.");
            papers[2].ConfigureAsSheetPaper(false, "EP1_FRAG_03", "악보조각 3", "거실에서 악보조각 3을 찾았습니다. 탁자 위 악보를 클릭해 끼워 맞추세요.");

            for (int i = 3; i < papers.Count; i++)
            {
                papers[i].ConfigureAsSheetPaper(true, "", "빈 연습지", "");
            }
        }

        private void RandomizeBlankSlotsInStage(GameObject stageRoot)
        {
            if (stageRoot == null) return;

            Transform slotsParent = stageRoot.transform.Find("BackgroundPuzzleSlots");
            if (slotsParent == null) return;

            // 맵 전체(18 x 12)에 고르게 분포된 8개 후보 위치 (플레이어 시작점 및 외벽과 겹치지 않음)
            List<Vector3> candidatePositions = new List<Vector3>
            {
                new Vector3(-4.2f,  2.8f, 0f),  // 좌상단
                new Vector3( 1.2f,  3.1f, 0f),  // 중상단
                new Vector3( 6.4f,  2.8f, 0f),  // 우상단
                new Vector3(-4.5f,  0.0f, 0f),  // 좌중앙
                new Vector3( 6.5f,  0.0f, 0f),  // 우중앙
                new Vector3(-4.0f, -3.1f, 0f),  // 좌하단
                new Vector3( 4.8f, -3.2f, 0f),  // 우하단
                new Vector3( 1.2f,  0.4f, 0f)   // 정중앙
            };

            // Fisher-Yates 셔플로 중복 없이 랜덤 3곳 선정
            for (int i = candidatePositions.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                Vector3 temp = candidatePositions[i];
                candidatePositions[i] = candidatePositions[j];
                candidatePositions[j] = temp;
            }

            int idx = 0;
            foreach (Transform child in slotsParent)
            {
                if (idx < candidatePositions.Count)
                {
                    child.position = candidatePositions[idx];
                    idx++;
                }
            }
        }

        public void BindMultiStageReferences(
            Text headerTxt,
            Text invTxt,
            Text promptTxt,
            GameObject dlgPanel,
            Text dlgSpeaker,
            Text dlgBody,
            GameObject choicePanel,
            Text choiceTitle,
            Text choiceDesc,
            Text choiceResult,
            Transform choiceBtnContainer,
            GameObject shopObj,
            GameObject stg1Obj,
            GameObject stg2Obj,
            GameObject stg3Obj,
            GameObject past1Obj,
            GameObject past2Obj,
            GameObject past3Obj,
            SpriteRenderer floorSr)
        {
            headerTitleText = headerTxt;
            inventoryStatusText = invTxt;
            promptText = promptTxt;
            dialogPanel = dlgPanel;
            dialogSpeakerText = dlgSpeaker;
            dialogBodyText = dlgBody;
            slotChoicePanel = choicePanel;
            slotChoiceTitleText = choiceTitle;
            slotChoiceDescText = choiceDesc;
            slotChoiceResultText = choiceResult;
            slotChoiceButtonContainer = choiceBtnContainer;
            repairShopRoot = shopObj;
            stage1Root = stg1Obj;
            stage2Root = stg2Obj;
            stage3Root = stg3Obj;
            pastMemoryStage1 = past1Obj;
            pastMemoryStage2 = past2Obj;
            pastMemoryStage3 = past3Obj;
            mainFloorRenderer = floorSr;
        }

        /// <summary>
        /// 거점(기억 수리점 대공방)과 스테이지 1~3(시계공/화가/수리공 기억 공간) 사이를 전환하고
        /// 넓어진 맵 크기에 맞춰 카메라 추적 범위를 갱신합니다.
        /// </summary>
        public void SwitchSpace(string targetSpace)
        {
            if (targetSpace == "SPACE_MEMORY_MAP") targetSpace = SpaceStage1;
            currentSpaceId = targetSpace;

            bool inShop = currentSpaceId == SpaceRepairShop;
            bool inStg1 = currentSpaceId == SpaceStage1;
            bool inStg2 = currentSpaceId == SpaceStage2;
            bool inStg3 = currentSpaceId == SpaceStage3;

            int stageNum = inStg2 ? 2 : (inStg3 ? 3 : 1);
            if (PuzzleManager.Instance != null)
            {
                PuzzleManager.Instance.CurrentStageNumber = stageNum;
            }
            if (StorySaveManager.Instance != null)
            {
                StorySaveManager.Instance.SetCurrentEpisode(stageNum);
            }

            if (repairShopRoot != null) repairShopRoot.SetActive(inShop);
            if (stage1Root != null) stage1Root.SetActive(inStg1);
            if (stage2Root != null) stage2Root.SetActive(inStg2);
            if (stage3Root != null) stage3Root.SetActive(inStg3);

            if (slotChoicePanel != null) slotChoicePanel.SetActive(false);

            PlayerController player = FindFirstObjectByType<PlayerController>();
            if (player != null)
            {
                player.IsMovementLocked = false;
                if (inShop)
                {
                    player.transform.position = new Vector3(1.2f, -2.6f, 0f);
                    // 대공방 맵 크기(16.0 x 11.5)에 맞춘 카메라 이동 범위
                    player.SetCameraBounds(new Vector2(-1.8f, -1.2f), new Vector2(3.8f, 1.2f), true);
                }
                else
                {
                    player.transform.position = new Vector3(1.2f, -3.2f, 0f);
                    // 확장된 스테이지 맵 크기(18.0 x 13.0)에 맞춘 카메라 이동 범위
                    player.SetCameraBounds(new Vector2(-2.6f, -2.0f), new Vector2(4.8f, 2.0f), true);
                }
            }

            if (typewriterCoroutine != null)
            {
                StopCoroutine(typewriterCoroutine);
                typewriterCoroutine = null;
            }

            if (dialogPanel != null)
            {
                dialogPanel.SetActive(true);
                if (inShop)
                {
                    dialogSpeakerText.text = "기억 수리점";
                    dialogBodyText.text = "오늘도 기억을 고치려는 손님들이 찾아왔습니다.\n손님들과 대화하거나 작업대 위의 물건을 눌러 기억 속으로 들어가 보세요.";
                }
                else if (inStg1)
                {
                    dialogSpeakerText.text = "노신부의 집 거실";
                    dialogBodyText.text = "거실 곳곳에 흩어진 악보 종이를 눌러 숨겨진 악보조각 3개를 찾아보세요.\n조각을 모은 뒤 탁자 위 악보를 클릭하면 조각을 끼워 맞출 수 있습니다.";
                }
                else if (inStg2)
                {
                    dialogSpeakerText.text = "[Ep.2 지우고 싶었던 후회 — 지하철]";
                    dialogBodyText.text = "승강장 곳곳에서 [찢어진 편지 조각 1, 2, 3]을 모아, 중앙의 대형 편지지 [빈 편지 1, 2, 3]을 완성하세요!\n편지가 완성되면 친구가 남긴 진심 어린 용서의 기억과 최종 퍼즐 제단이 열립니다.";
                }
                else if (inStg3)
                {
                    dialogSpeakerText.text = "[Ep.3 기억 수리공의 방 — 초현실적 무의식의 공간]";
                    dialogBodyText.text = "무의식 공간 곳곳에서 [기억 파편 1, 2, 3]을 모아, 중앙의 대형 기억 석판 [빈 기억 1, 2, 3]을 완성하세요!\n석판이 완성되면 과거 기억 수리점을 열게 된 결정적 사건의 진실이 열립니다.";
                }
            }

            RefreshHUD();
            HandleTargetChanged(InteractionManager.Instance != null ? InteractionManager.Instance.CurrentTarget : null);
            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.PlayBGMForSpace(currentSpaceId);
            }
        }

        public void EnterRepairShop()
        {
            if (SoundManager.Instance != null) SoundManager.Instance.PlayPortal();
            FadeAndExecute(() => SwitchSpace(SpaceRepairShop));
        }
        public void EnterStage1()
        {
            if (SoundManager.Instance != null) SoundManager.Instance.PlayPortal();
            FadeAndExecute(() => SwitchSpace(SpaceStage1));
        }
        public void EnterStage2()
        {
            if (SoundManager.Instance != null) SoundManager.Instance.PlayPortal();
            FadeAndExecute(() => SwitchSpace(SpaceStage2));
        }
        public void EnterStage3()
        {
            if (SoundManager.Instance != null) SoundManager.Instance.PlayPortal();
            FadeAndExecute(() => SwitchSpace(SpaceStage3));
        }

        private void HandlePortalTriggered(string destinationSpaceId)
        {
            if (SoundManager.Instance != null) SoundManager.Instance.PlayPortal();
            FadeAndExecute(() => SwitchSpace(destinationSpaceId));
        }

        public void ResetPuzzleMap()
        {
            if (StorySaveManager.Instance != null)
            {
                StorySaveManager.Instance.ResetSaveData();
            }

            if (PuzzleManager.Instance != null)
            {
                PuzzleManager.Instance.ResetMapPuzzleState();
            }

            InteractableObject[] allObjs = FindObjectsByType<InteractableObject>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (InteractableObject obj in allObjs)
            {
                if (obj.Type == InteractionType.ClueFragment)
                {
                    obj.ResetClueState();
                }
                else if (obj.Type == InteractionType.MapBlankSlot)
                {
                    obj.ResetBlankSlotState(Color.white, $"[{obj.DisplayName}]");
                }
            }

            if (pastMemoryStage1 != null) pastMemoryStage1.SetActive(false);
            if (pastMemoryStage2 != null) pastMemoryStage2.SetActive(false);
            if (pastMemoryStage3 != null) pastMemoryStage3.SetActive(false);

            // 맵 전체에서 비어진 배경 3곳을 랜덤 위치에 배치
            RandomizeAllStageBlankSlots();

            SwitchSpace(SpaceRepairShop);
        }

        public void RefreshHUD()
        {
            bool inShop = currentSpaceId == SpaceRepairShop;
            int stg = PuzzleManager.Instance != null ? PuzzleManager.Instance.CurrentStageNumber : 1;
            int filled = PuzzleManager.Instance != null ? PuzzleManager.Instance.FilledBlankSlots : 0;
            int total = 3;
            bool mapDone = PuzzleManager.Instance != null && PuzzleManager.Instance.IsMemoryMapCompleted;
            bool orderDone = PuzzleManager.Instance != null && PuzzleManager.Instance.IsOrderPuzzleSolved;
            bool contradictionDone = PuzzleManager.Instance != null && PuzzleManager.Instance.IsContradictionPuzzleSolved;
            bool allCleared = PuzzleManager.Instance != null && PuzzleManager.Instance.IsEpisodeFullyRepaired;

            string stageTitle = stg == 1 ? "Ep.1 빛바래지 않는 멜로디" : (stg == 2 ? "Ep.2 지우고 싶었던 후회" : "Ep.3 기억 수리공의 방");

            if (headerTitleText != null)
            {
                if (inShop)
                {
                    headerTitleText.text = "기억 수리점 공방 - 손님과 대화하거나 작업대로 입장하세요.";
                }
                else if (stg == 1)
                {
                    headerTitleText.text = allCleared
                        ? "노신부의 기억 수리가 완료되었습니다. 수리점으로 돌아가 보세요."
                        : mapDone
                            ? "악보가 완성되었습니다. 위쪽의 과거 기억을 확인한 뒤 기억 수리 제단을 조사하세요."
                            : $"거실 곳곳에서 악보조각을 찾아 탁자 위 악보를 완성하세요 ({filled}/{total})";
                }
                else
                {
                    headerTitleText.text = allCleared
                        ? $"{stageTitle} - 기억 수리가 완료되었습니다. 수리점으로 돌아가 보세요."
                        : mapDone
                            ? $"{stageTitle} - 위쪽의 과거 기억을 확인한 뒤 기억 수리 제단을 조사하세요."
                            : $"{stageTitle} - 기억조각을 모아 빈 배경을 복원하세요 ({filled}/{total})";
                }
            }

            if (inventoryStatusText != null)
            {
                List<string> clues = StorySaveManager.Instance != null
                    ? StorySaveManager.Instance.CurrentSaveData.collectedClueIds
                    : new List<string>();

                bool c1 = PuzzleManager.Instance != null && PuzzleManager.Instance.IsStageFullyRepaired(1);
                bool c2 = PuzzleManager.Instance != null && PuzzleManager.Instance.IsStageFullyRepaired(2);
                bool c3 = PuzzleManager.Instance != null && PuzzleManager.Instance.IsStageFullyRepaired(3);

                System.Text.StringBuilder sb = new System.Text.StringBuilder();
                if (inShop)
                {
                    sb.AppendLine("<b><color=#F2D488>기억 수리점</color></b>");
                    sb.AppendLine("<color=#7A6448>──────────</color>");
                    sb.AppendLine("<b>의뢰 현황</b>");
                    sb.AppendLine(c1 ? "<color=#66E699>완료</color>  Ep.1 노신부" : "<color=#C4B8A4>진행</color>  Ep.1 노신부");
                    sb.AppendLine(c2 ? "<color=#66E699>완료</color>  Ep.2 중년 여성" : "<color=#C4B8A4>진행</color>  Ep.2 중년 여성");
                    sb.AppendLine(c3 ? "<color=#66E699>완료</color>  Ep.3 기억 수리공" : "<color=#C4B8A4>진행</color>  Ep.3 기억 수리공");
                }
                else
                {
                    string prefix = $"EP{stg}_FRAG_";
                    bool has1 = clues.Contains(prefix + "01");
                    bool has2 = clues.Contains(prefix + "02");
                    bool has3 = clues.Contains(prefix + "03");
                    string pieceName = stg == 1 ? "악보조각" : "기억조각";
                    string step1Name = stg == 1 ? $"악보 복원 ({filled}/{total})" : $"배경 복원 ({filled}/{total})";

                    sb.AppendLine($"<b><color=#F2D488>{stageTitle}</color></b>");
                    sb.AppendLine("<color=#7A6448>──────────</color>");
                    sb.AppendLine("<b>보유 조각</b>");
                    sb.AppendLine(has1 ? $"<color=#FFE066>{pieceName} 1  보유</color>" : $"<color=#887E74>{pieceName} 1  미발견</color>");
                    sb.AppendLine(has2 ? $"<color=#88EEAA>{pieceName} 2  보유</color>" : $"<color=#887E74>{pieceName} 2  미발견</color>");
                    sb.AppendLine(has3 ? $"<color=#F0A8EE>{pieceName} 3  보유</color>" : $"<color=#887E74>{pieceName} 3  미발견</color>");
                    sb.AppendLine();
                    sb.AppendLine("<b>진행 단계</b>");
                    sb.AppendLine(mapDone ? $"<color=#66E699>완료</color>  {step1Name}" : $"<color=#F2D488>진행</color>  {step1Name}");
                    sb.AppendLine(orderDone ? "<color=#66E699>완료</color>  기억 순서 맞추기" : "<color=#887E74>대기</color>  기억 순서 맞추기");
                    sb.AppendLine(contradictionDone ? "<color=#66E699>완료</color>  잘못된 기억 찾기" : "<color=#887E74>대기</color>  잘못된 기억 찾기");
                }

                inventoryStatusText.text = sb.ToString();
            }
        }

        private void HandleTargetChanged(InteractableObject target)
        {
            if (promptText == null) return;

            if (target == null)
            {
                bool inShop = currentSpaceId == SpaceRepairShop;
                if (inShop)
                {
                    promptText.text = "이동해서 손님과 대화하거나 작업대로 입장하세요.";
                }
                else if (currentSpaceId == SpaceStage1)
                {
                    promptText.text = "거실을 돌아다니며 악보 종이와 탁자 위 악보를 조사해 보세요.";
                }
                else
                {
                    promptText.text = "맵을 돌아다니며 기억조각과 빈 배경을 조사해 보세요.";
                }
                promptText.color = new Color(0.85f, 0.9f, 1f, 1f);
                return;
            }

            if (target.Type == InteractionType.ClueFragment)
            {
                promptText.text = $"{target.DisplayName} 조사하기";
                promptText.color = new Color(1f, 0.92f, 0.35f, 1f);
            }
            else if (target.Type == InteractionType.MapBlankSlot)
            {
                promptText.text = $"{target.DisplayName} 복원하기";
                promptText.color = new Color(0.45f, 0.95f, 1f, 1f);
            }
            else if (target.Type == InteractionType.NPCDialog)
            {
                promptText.text = $"{target.DisplayName} 대화하기";
                promptText.color = new Color(0.65f, 1f, 0.75f, 1f);
            }
            else if (target.Type == InteractionType.PuzzleTrigger)
            {
                promptText.text = $"{target.DisplayName} 조사하기";
                promptText.color = new Color(1f, 0.75f, 0.95f, 1f);
            }
            else if (target.Type == InteractionType.SpacePortal)
            {
                promptText.text = $"{target.DisplayName} 이동하기";
                promptText.color = new Color(0.55f, 1f, 0.95f, 1f);
            }
            else if (target.Type == InteractionType.MusicSheetTable)
            {
                promptText.text = $"{target.DisplayName} 열기";
                promptText.color = new Color(1f, 0.92f, 0.45f, 1f);
            }
        }

        /// <summary>
        /// Ep.1 거실 커피 테이블의 [탁자 위 악보]를 클릭하거나 E/Space로 열었을 때
        /// 화면 중앙에 대형 악보 팝업을 띄우고 1·2·3마디에 악보 조각을 끼워 맞추게 합니다.
        /// </summary>
        private void HandleMusicSheetTableOpened()
        {
            if (slotChoicePanel == null) return;
            if (SoundManager.Instance != null) SoundManager.Instance.PlayButtonClick();

            slotChoicePanel.SetActive(true);
            PlayerController player = FindFirstObjectByType<PlayerController>();
            if (player != null) player.IsMovementLocked = true;

            RebuildEp1MusicSheetModalUI();
        }

        private void RebuildEp1MusicSheetModalUI()
        {
            ClearContainer(slotChoiceButtonContainer);
            if (slotChoiceButtonContainer == null) return;

            int filledCount = (ep1MeasureFilled[0] ? 1 : 0) + (ep1MeasureFilled[1] ? 1 : 0) + (ep1MeasureFilled[2] ? 1 : 0);
            if (slotChoiceTitleText != null)
            {
                slotChoiceTitleText.text = $"노신부의 낡은 악보 ({filledCount}/3)";
            }
            if (slotChoiceDescText != null)
            {
                slotChoiceDescText.text = "아래에 보유한 악보조각을 선택한 뒤 악보의 가려진곳을 끼워 맞추세요.";
            }
            if (slotChoiceResultText != null)
            {
                string selectedLabel = selectedEp1PieceId == "EP1_FRAG_01" ? "악보조각 1"
                    : selectedEp1PieceId == "EP1_FRAG_02" ? "악보조각 2"
                    : selectedEp1PieceId == "EP1_FRAG_03" ? "악보조각 3" : "";

                slotChoiceResultText.text = filledCount >= 3
                    ? "<color=#55FF88>노신부의 멜로디 악보가 완성되었습니다.</color>"
                    : string.IsNullOrEmpty(selectedLabel)
                        ? "아래에서 끼워 넣을 악보조각을 선택하세요."
                        : $"<color=#FFE066>{selectedLabel} 선택됨</color> 위 악보의 가려진 곳을 클릭하세요.";
            }

            // 1. 대형 악보 이미지 + 3개 마디 슬롯 오버레이 행 생성
            GameObject sheetRow = new GameObject("MusicSheetBoardPreview");
            sheetRow.transform.SetParent(slotChoiceButtonContainer, false);
            LayoutElement rowLe = sheetRow.AddComponent<LayoutElement>();
            rowLe.preferredHeight = 132f;
            rowLe.flexibleWidth = 1f;

            Image sheetImg = sheetRow.AddComponent<Image>();
            Sprite boardSpr = Resources.Load<Sprite>("GeneratedSprites/Spr_Board_MusicSheet");
            if (boardSpr != null)
            {
                sheetImg.sprite = boardSpr;
                sheetImg.preserveAspect = false;
                sheetImg.color = Color.white;
            }
            else
            {
                sheetImg.color = new Color(0.95f, 0.90f, 0.76f, 1f);
            }

            // 3개 마디 클릭 영역 (1마디: 0.03~0.34, 2마디: 0.35~0.66, 3마디: 0.67~0.97)
            CreateMeasureSlotOverlay(sheetRow.transform, 0, "EP1_FRAG_01", "1마디", new Vector2(0.03f, 0.12f), new Vector2(0.34f, 0.88f));
            CreateMeasureSlotOverlay(sheetRow.transform, 1, "EP1_FRAG_02", "2마디", new Vector2(0.35f, 0.12f), new Vector2(0.66f, 0.88f));
            CreateMeasureSlotOverlay(sheetRow.transform, 2, "EP1_FRAG_03", "3마디", new Vector2(0.67f, 0.12f), new Vector2(0.97f, 0.88f));

            // 2. 보유 중인 악보 조각 1, 2, 3 선택 버튼
            List<string> collected = StorySaveManager.Instance != null
                ? StorySaveManager.Instance.CurrentSaveData.collectedClueIds
                : new List<string>();

            CreateEp1PieceSelectButton("EP1_FRAG_01", "악보조각 1", collected.Contains("EP1_FRAG_01"), ep1MeasureFilled[0]);
            CreateEp1PieceSelectButton("EP1_FRAG_02", "악보조각 2", collected.Contains("EP1_FRAG_02"), ep1MeasureFilled[1]);
            CreateEp1PieceSelectButton("EP1_FRAG_03", "악보조각 3", collected.Contains("EP1_FRAG_03"), ep1MeasureFilled[2]);

            CreateActionButton(slotChoiceButtonContainer, "닫기", CloseSlotChoicePanel, new Color(0.45f, 0.25f, 0.25f, 1f));
        }

        private void CreateMeasureSlotOverlay(Transform parent, int measureIndex, string requiredFragId, string label, Vector2 aMin, Vector2 aMax)
        {
            GameObject slotObj = new GameObject($"MeasureSlot_{measureIndex + 1}");
            slotObj.transform.SetParent(parent, false);
            RectTransform rt = slotObj.AddComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            bool isFilled = ep1MeasureFilled[measureIndex];
            Image img = slotObj.AddComponent<Image>();
            img.color = isFilled
                ? new Color(0.2f, 0.9f, 0.5f, 0.08f) // 복원되면 투명해져서 실제 악보 음표가 선명하게 드러남!
                : new Color(0.08f, 0.07f, 0.16f, 0.92f);

            Button btn = slotObj.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.interactable = !isFilled;
            btn.onClick.AddListener(() =>
            {
                if (string.IsNullOrEmpty(selectedEp1PieceId))
                {
                    if (slotChoiceResultText != null)
                        slotChoiceResultText.text = "<color=#FF9966>먼저 아래에서 끼워 넣을 악보조각을 선택해 주세요.</color>";
                    return;
                }

                if (string.Equals(selectedEp1PieceId, requiredFragId, StringComparison.Ordinal))
                {
                    ep1MeasureFilled[measureIndex] = true;
                    selectedEp1PieceId = "";
                    if (SoundManager.Instance != null) SoundManager.Instance.PlaySlotRestored();

                    int count = (ep1MeasureFilled[0] ? 1 : 0) + (ep1MeasureFilled[1] ? 1 : 0) + (ep1MeasureFilled[2] ? 1 : 0);
                    if (PuzzleManager.Instance != null)
                    {
                        PuzzleManager.Instance.CompleteStageMusicSheetBoard(1, count);
                    }
                    RefreshHUD();
                    RebuildEp1MusicSheetModalUI();
                }
                else
                {
                    if (SoundManager.Instance != null) SoundManager.Instance.PlayPuzzleFail();
                    if (slotChoiceResultText != null)
                        slotChoiceResultText.text = $"<color=#FF6666>{measureIndex + 1}마디에는 다른 조각이 들어갑니다. 다시 맞춰 보세요.</color>";
                }
            });

            if (!isFilled)
            {
                GameObject txtObj = new GameObject("Text");
                txtObj.transform.SetParent(slotObj.transform, false);
                RectTransform trt = txtObj.AddComponent<RectTransform>();
                trt.anchorMin = Vector2.zero;
                trt.anchorMax = Vector2.one;
                trt.offsetMin = Vector2.zero;
                trt.offsetMax = Vector2.zero;

                Text txt = txtObj.AddComponent<Text>();
                txt.font = headerTitleText != null && headerTitleText.font != null
                    ? headerTitleText.font
                    : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                txt.text = label;
                txt.fontSize = 15;
                txt.alignment = TextAnchor.MiddleCenter;
                txt.color = new Color(1f, 0.88f, 0.45f, 1f);
            }
        }

        private void CreateEp1PieceSelectButton(string fragId, string label, bool isCollected, bool isAlreadyPlaced)
        {
            if (isAlreadyPlaced)
            {
                CreateActionButton(slotChoiceButtonContainer, $"{label} 완료", () => { }, new Color(0.18f, 0.48f, 0.34f, 0.9f));
                return;
            }
            if (!isCollected)
            {
                CreateActionButton(slotChoiceButtonContainer, $"{label} 미발견", () =>
                {
                    if (slotChoiceResultText != null)
                        slotChoiceResultText.text = $"<color=#FF8888>아직 {label}을 찾지 못했습니다. 거실의 악보 종이들을 조사해 보세요.</color>";
                }, new Color(0.22f, 0.24f, 0.28f, 0.85f));
                return;
            }

            bool isSelected = string.Equals(selectedEp1PieceId, fragId, StringComparison.Ordinal);
            Color col = isSelected ? new Color(0.75f, 0.56f, 0.16f, 1f) : new Color(0.20f, 0.42f, 0.62f, 0.95f);
            string btnText = isSelected ? $"{label} 선택됨" : label;
            CreateActionButton(slotChoiceButtonContainer, btnText, () =>
            {
                if (SoundManager.Instance != null) SoundManager.Instance.PlayButtonClick();
                selectedEp1PieceId = fragId;
                RebuildEp1MusicSheetModalUI();
            }, col);
        }

        private void HandleClueCollected(string clueId, string title, string description)
        {
            if (SoundManager.Instance != null) SoundManager.Instance.PlayCluePickup();
            if (!string.IsNullOrEmpty(clueId) && clueId.StartsWith("EP1_", StringComparison.Ordinal))
            {
                ShowDialogWithTypewriter($"{title} 획득", description);
            }
            else
            {
                ShowDialogWithTypewriter($"{title} 획득", $"{description}\n빈 배경 칸에 끼워 넣어 보세요.");
            }
            RefreshHUD();
        }

        private void HandleDialogPrinted(string speaker, string line, int step, int total)
        {
            ShowDialogWithTypewriter($"{speaker} ({step}/{total})", line);
        }

        private void HandleBlankSlotInteracted(InteractableObject blankSlot)
        {
            if (blankSlot == null || blankSlot.IsSlotFilled) return;

            activeBlankSlot = blankSlot;
            if (slotChoicePanel != null) slotChoicePanel.SetActive(true);

            PlayerController player = FindFirstObjectByType<PlayerController>();
            if (player != null) player.IsMovementLocked = true;

            int stg = PuzzleManager.Instance != null ? PuzzleManager.Instance.CurrentStageNumber : 1;
            if (slotChoiceTitleText != null)
            {
                slotChoiceTitleText.text = $"[Ep.{stg} 퍼즐 ③ 배경 복원] {blankSlot.DisplayName}";
            }
            if (slotChoiceDescText != null)
            {
                slotChoiceDescText.text = "보유 중인 기억조각(1, 2, 3) 중 이 빈칸의 배경에 알맞은 조각을 선택하세요.";
            }
            if (slotChoiceResultText != null)
            {
                slotChoiceResultText.text = "조각 버튼을 클릭해 끊어진 배경을 이어 주세요.";
            }

            RebuildSlotChoiceButtons(stg);
        }

        private void RebuildSlotChoiceButtons(int stg)
        {
            ClearContainer(slotChoiceButtonContainer);
            if (slotChoiceButtonContainer == null) return;

            List<string> collected = StorySaveManager.Instance != null
                ? StorySaveManager.Instance.CurrentSaveData.collectedClueIds
                : new List<string>();

            string prefix = $"EP{stg}_FRAG_";
            string desc1 = stg == 1 ? "첫 소절 음표 조각" : (stg == 2 ? "찢어진 편지 첫 조각" : "거실의 음표 기억 파편");
            string desc2 = stg == 1 ? "거실 테이블 악보 조각" : (stg == 2 ? "지하철 승차권 조각" : "지하철의 편지 기억 파편");
            string desc3 = stg == 1 ? "마지막 화음 음표 조각" : (stg == 2 ? "용서의 편지 마지막 조각" : "수리점 열쇠·가족 사진 파편");

            CreateFragmentOptionButton(prefix + "01", $"기억조각 1 ({desc1})", collected.Contains(prefix + "01"));
            CreateFragmentOptionButton(prefix + "02", $"기억조각 2 ({desc2})", collected.Contains(prefix + "02"));
            CreateFragmentOptionButton(prefix + "03", $"기억조각 3 ({desc3})", collected.Contains(prefix + "03"));

            CreateActionButton(slotChoiceButtonContainer, "✕ 닫기", CloseSlotChoicePanel, new Color(0.45f, 0.25f, 0.25f, 1f));
        }

        private void CreateFragmentOptionButton(string fragId, string label, bool isCollected)
        {
            if (!isCollected)
            {
                CreateActionButton(slotChoiceButtonContainer, $"[미보유] {label} — 먼저 맵에서 아이템을 주우세요", () =>
                {
                    if (slotChoiceResultText != null)
                    {
                        slotChoiceResultText.text = $"<color=#FF8888>아직 '{label}' 아이템을 줍지 않았습니다!</color>";
                    }
                }, new Color(0.22f, 0.24f, 0.28f, 0.85f));
                return;
            }

            CreateActionButton(slotChoiceButtonContainer, $"▶ {label} 끼워 넣기", () =>
            {
                if (PuzzleManager.Instance != null && activeBlankSlot != null)
                {
                    PuzzleManager.Instance.TryPlaceFragmentIntoBlankSlot(activeBlankSlot, fragId);
                }
            }, new Color(0.20f, 0.42f, 0.62f, 0.95f));
        }

        private void HandleSlotPlacementAttempted(InteractableObject slot, string triedFragId, bool success)
        {
            if (success)
            {
                if (SoundManager.Instance != null) SoundManager.Instance.PlaySlotRestored();
                CloseSlotChoicePanel();
                int filled = PuzzleManager.Instance != null ? PuzzleManager.Instance.FilledBlankSlots : 0;
                ShowDialogWithTypewriter($"배경 퍼즐 복원 성공! ({slot.DisplayName})", $"기억조각이 비어진 배경에 딱 맞아떨어지며 공간이 복원되었습니다! (진행도: {filled}/3)");
                RefreshHUD();
            }
            else
            {
                if (SoundManager.Instance != null) SoundManager.Instance.PlayPuzzleFail();
                if (slotChoiceResultText != null)
                {
                    slotChoiceResultText.text = $"<color=#FF6666>✕ 선택한 조각은 이 배경 빈칸({slot.DisplayName})과 맞지 않습니다! 다른 번호의 기억조각을 넣어보세요.</color>";
                }
            }
        }

        private void HandleStageMemoryMapCompleted(int stageNum)
        {
            if (stageNum == 1 && pastMemoryStage1 != null) pastMemoryStage1.SetActive(true);
            if (stageNum == 2 && pastMemoryStage2 != null) pastMemoryStage2.SetActive(true);
            if (stageNum == 3 && pastMemoryStage3 != null) pastMemoryStage3.SetActive(true);

            if (SoundManager.Instance != null) SoundManager.Instance.PlayPuzzleSuccess();

            if (stageNum == 1)
            {
                ShowDialogWithTypewriter(
                    "악보 완성",
                    "노신부의 악보가 모두 완성되었습니다.\n위쪽의 과거 기억 3곳을 확인한 뒤 기억 수리 제단을 조사해 보세요."
                );
            }
            else
            {
                ShowDialogWithTypewriter(
                    "기억 공간 복원 완료",
                    "비어 있던 공간이 모두 복원되었습니다.\n위쪽의 과거 기억 3곳을 확인한 뒤 기억 수리 제단을 조사해 보세요."
                );
            }

            RefreshHUD();
        }

        private void HandleFinalPuzzleOpened(string puzzleId, PuzzleType puzzleType)
        {
            if (slotChoicePanel == null) return;
            slotChoicePanel.SetActive(true);

            int stg = PuzzleManager.Instance != null ? PuzzleManager.Instance.CurrentStageNumber : 1;
            bool orderSolved = PuzzleManager.Instance != null && PuzzleManager.Instance.IsOrderPuzzleSolved;
            bool contradictionSolved = PuzzleManager.Instance != null && PuzzleManager.Instance.IsContradictionPuzzleSolved;

            if (!orderSolved)
            {
                BuildChronologicalOrderStageUI(stg);
            }
            else if (!contradictionSolved)
            {
                BuildContradictionSpottingStageUI(stg);
            }
            else
            {
                BuildEpisodeCompletedStageUI(stg);
            }
        }

        private void BuildChronologicalOrderStageUI(int stg)
        {
            submittedOrderList.Clear();
            submittedOrderLabels.Clear();
            ClearContainer(slotChoiceButtonContainer);

            if (slotChoiceTitleText != null)
            {
                slotChoiceTitleText.text = "기억 순서 맞추기";
            }
            if (slotChoiceDescText != null)
            {
                slotChoiceDescText.text = "확인한 과거의 기억 3가지를 시간 순서대로 선택하세요.";
            }
            if (slotChoiceResultText != null)
            {
                slotChoiceResultText.text = "선택한 순서: 없음";
            }

            if (stg == 1)
            {
                CreateOrderItemButton("STEP_2", "목수의 결심", "가족의 반대로 음악가의 꿈을 접고 평생 목수로 살아가기로 결심한 날");
                CreateOrderItemButton("STEP_3", "거실의 멜로디", "지친 하루 끝에 집 거실 테이블 앞에서 마음속 멜로디를 흥얼거리며 버텨낸 나날");
                CreateOrderItemButton("STEP_1", "어린 시절", "어린 시절 집 거실에서 처음 악기를 만지며 음악을 사랑하게 되었던 설레는 순간");
            }
            else if (stg == 2)
            {
                CreateOrderItemButton("STEP_2", "다툼과 이별", "사소한 오해로 크게 다툰 뒤 지하철역 승강장에서 서로 등을 돌리고 헤어진 날");
                CreateOrderItemButton("STEP_3", "남겨진 편지", "화해를 바랐던 친구가 지하철역 승강장 벤치에 남겨둔 진심 어린 용서의 편지");
                CreateOrderItemButton("STEP_1", "함께한 퇴근길", "매일 퇴근길 지하철역에서 만나 웃으며 함께 집으로 돌아가던 행복한 시절");
            }
            else
            {
                CreateOrderItemButton("STEP_2", "수리점의 시간", "고통을 피하기 위해 스스로를 기억 수리점에 가두고 타인의 기억만 고쳐온 시간");
                CreateOrderItemButton("STEP_3", "마주할 용기", "손님들의 기억을 복원하며 마침내 자신의 진짜 과거와 마주할 용기를 얻은 순간");
                CreateOrderItemButton("STEP_1", "이별의 날", "소중한 사람과의 갑작스러운 이별과 거대한 기억의 사고를 겪었던 날");
            }

            CreateActionButton(slotChoiceButtonContainer, "순서 다시 선택", () =>
            {
                submittedOrderList.Clear();
                submittedOrderLabels.Clear();
                if (slotChoiceResultText != null)
                {
                    slotChoiceResultText.text = "선택이 초기화되었습니다. 시간 순서대로 다시 골라 보세요.";
                }
            }, new Color(0.32f, 0.34f, 0.42f, 0.95f));

            CreateActionButton(slotChoiceButtonContainer, "정답 확인", () =>
            {
                List<string> correctOrder = new List<string> { "STEP_1", "STEP_2", "STEP_3" };
                bool ok = PuzzleManager.Instance != null &&
                          PuzzleManager.Instance.VerifyChronologicalOrder($"PUZ_EP{stg}_ORDER", submittedOrderList, correctOrder);

                if (ok)
                {
                    RefreshHUD();
                    BuildContradictionSpottingStageUI(stg);
                }
                else if (slotChoiceResultText != null)
                {
                    slotChoiceResultText.text = "<color=#FF6666>시간 순서가 맞지 않습니다. 다시 선택해 보세요.</color>";
                }
            }, new Color(0.18f, 0.55f, 0.36f, 1f));

            CreateActionButton(slotChoiceButtonContainer, "닫기", CloseSlotChoicePanel, new Color(0.45f, 0.25f, 0.25f, 1f));
        }

        private void CreateOrderItemButton(string itemId, string shortLabel, string label)
        {
            CreateActionButton(slotChoiceButtonContainer, label, () =>
            {
                if (!submittedOrderList.Contains(itemId))
                {
                    submittedOrderList.Add(itemId);
                    submittedOrderLabels.Add(shortLabel);
                    if (slotChoiceResultText != null)
                    {
                        slotChoiceResultText.text = $"선택한 순서 ({submittedOrderList.Count}/3): " + string.Join(" > ", submittedOrderLabels);
                    }
                }
            }, new Color(0.20f, 0.36f, 0.56f, 0.95f));
        }

        private void BuildContradictionSpottingStageUI(int stg)
        {
            selectedStatementId = "";
            selectedEvidenceId = "EVID_TRUE";
            ClearContainer(slotChoiceButtonContainer);

            if (slotChoiceTitleText != null)
            {
                slotChoiceTitleText.text = "잘못된 기억 찾기";
            }
            if (slotChoiceDescText != null)
            {
                slotChoiceDescText.text = "의뢰인이 했던 말 중 과거의 기억과 맞지 않는 문장을 선택하세요.";
            }
            if (slotChoiceResultText != null)
            {
                slotChoiceResultText.text = "<color=#55FF88>기억 순서를 맞췄습니다.</color> 잘못된 기억을 선택해 주세요.";
            }

            string stmtTrue = stg == 1
                ? "\"젊은 시절 음악가를 꿈꿨지만 가족의 반대로 평생 목수로 살아왔네.\""
                : stg == 2
                    ? "\"매일 퇴근길 지하철역에서 친구와 만나 웃으며 함께 집에 돌아가곤 했어요.\""
                    : "\"나는 타인의 부서진 기억을 고치며 이 기억 수리점을 운영해 왔어.\"";

            string stmtFalse = stg == 1
                ? "\"음악을 포기한 뒤로 그 노래는 내 삶에서 아무 의미 없이 완전히 사라져 버렸어.\""
                : stg == 2
                    ? "\"친구는 끝까지 나를 원망하며 떠났으니 이 기억은 아예 지워버려야만 해요.\""
                    : "\"나는 과거도 상처도 없는 그저 타인의 기억을 구경하는 관찰자일 뿐이야.\"";

            CreateActionButton(slotChoiceButtonContainer, stmtTrue, () =>
            {
                selectedStatementId = "STMT_TRUE";
                if (slotChoiceResultText != null)
                {
                    slotChoiceResultText.text = "첫 번째 문장을 선택했습니다.";
                }
            }, new Color(0.22f, 0.32f, 0.48f, 0.95f));

            CreateActionButton(slotChoiceButtonContainer, stmtFalse, () =>
            {
                selectedStatementId = "STMT_CONTRADICTION";
                if (slotChoiceResultText != null)
                {
                    slotChoiceResultText.text = "두 번째 문장을 선택했습니다.";
                }
            }, new Color(0.22f, 0.32f, 0.48f, 0.95f));

            CreateActionButton(slotChoiceButtonContainer, "정답 확인", () =>
            {
                bool ok = PuzzleManager.Instance != null &&
                          PuzzleManager.Instance.VerifyContradictionSpotting(
                              $"PUZ_EP{stg}_CONTRADICTION",
                              selectedStatementId,
                              selectedEvidenceId,
                              "STMT_CONTRADICTION",
                              "EVID_TRUE");

                if (ok)
                {
                    RefreshHUD();
                    BuildEpisodeCompletedStageUI(stg);
                }
                else if (slotChoiceResultText != null)
                {
                    slotChoiceResultText.text = "<color=#FF6666>이 문장은 과거의 기억과 일치합니다. 다른 문장을 선택해 보세요.</color>";
                }
            }, new Color(0.18f, 0.55f, 0.36f, 1f));

            CreateActionButton(slotChoiceButtonContainer, "닫기", CloseSlotChoicePanel, new Color(0.45f, 0.25f, 0.25f, 1f));
        }

        private void BuildEpisodeCompletedStageUI(int stg)
        {
            ClearContainer(slotChoiceButtonContainer);

            if (stg == 1 && SoundManager.Instance != null)
            {
                SoundManager.Instance.PlayEp1RestoredMelodyBgm();
            }

            if (slotChoiceTitleText != null)
            {
                slotChoiceTitleText.text = "기억 수리 완료";
            }
            if (slotChoiceDescText != null)
            {
                slotChoiceDescText.text = stg == 1
                    ? "노신부가 과거에 만들었던 빛바래지 않는 멜로디가 다시 울려 퍼집니다."
                    : "흩어졌던 과거의 기억을 모두 바로잡았습니다.";
            }
            if (slotChoiceResultText != null)
            {
                slotChoiceResultText.text = "<color=#55FF88>완성된 기억 공간을 둘러보거나 귀환 포털로 수리점에 돌아갈 수 있습니다.</color>";
            }

            if (stg == 3)
            {
                CreateActionButton(slotChoiceButtonContainer, "엔딩 보기", () =>
                {
                    CloseSlotChoicePanel();
                    ShowEndingCredits();
                }, new Color(0.52f, 0.32f, 0.68f, 1f));
            }

            CreateActionButton(slotChoiceButtonContainer, "닫기", CloseSlotChoicePanel, new Color(0.35f, 0.38f, 0.48f, 1f));
        }

        private void HandleEpisodeFullyRepaired()
        {
            RefreshHUD();
        }

        private void CloseSlotChoicePanel()
        {
            if (slotChoicePanel != null) slotChoicePanel.SetActive(false);
            activeBlankSlot = null;

            if (PuzzleManager.Instance != null && PuzzleManager.Instance.IsPuzzleWindowOpen)
            {
                PuzzleManager.Instance.ClosePuzzle();
            }

            PlayerController player = FindFirstObjectByType<PlayerController>();
            if (player != null) player.IsMovementLocked = false;
        }

        private void ClearContainer(Transform container)
        {
            if (container == null) return;
            for (int i = container.childCount - 1; i >= 0; i--)
            {
                Destroy(container.GetChild(i).gameObject);
            }
        }

        private void CreateActionButton(Transform parent, string text, UnityEngine.Events.UnityAction onClick, Color bgColor)
        {
            GameObject btnObj = new GameObject("Btn_" + text);
            btnObj.transform.SetParent(parent, false);

            Image img = btnObj.AddComponent<Image>();
            img.color = bgColor;
            Sprite btnSpr = Resources.Load<Sprite>("GeneratedSprites/Spr_UI_Button");
            if (btnSpr != null)
            {
                img.sprite = btnSpr;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 0.6f;
            }

            Button btn = btnObj.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(onClick);

            LayoutElement le = btnObj.AddComponent<LayoutElement>();
            le.preferredHeight = 36f;
            le.flexibleWidth = 1f;

            GameObject txtObj = new GameObject("Text");
            txtObj.transform.SetParent(btnObj.transform, false);
            RectTransform rt = txtObj.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(10f, 2f);
            rt.offsetMax = new Vector2(-10f, -2f);

            Text txt = txtObj.AddComponent<Text>();
            txt.font = headerTitleText != null && headerTitleText.font != null
                ? headerTitleText.font
                : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.text = text;
            txt.fontSize = 14;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = new Color(0.98f, 0.96f, 0.92f, 1f);
            Shadow sh = txtObj.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.7f);
            sh.effectDistance = new Vector2(1f, -1f);
        }
    }
}
