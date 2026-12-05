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
        private string selectedStatementId = "";
        private string selectedEvidenceId = "";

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
        }

        private void OnDisable()
        {
            InteractableObject.OnDialogPrinted -= HandleDialogPrinted;
            InteractableObject.OnClueCollected -= HandleClueCollected;
            InteractableObject.OnBlankSlotInteracted -= HandleBlankSlotInteracted;
            InteractableObject.OnPortalTriggered -= HandlePortalTriggered;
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
        /// 각 스테이지(1번맵 집 거실, 2번맵 지하철역, 3번맵 기억 속 공간)의
        /// 비어진 배경 퍼즐 칸 3개를 맵 전체 후보 좌표 중 랜덤으로 3곳 선택해 배치합니다.
        /// </summary>
        public void RandomizeAllStageBlankSlots()
        {
            RandomizeBlankSlotsInStage(stage1Root);
            RandomizeBlankSlotsInStage(stage2Root);
            RandomizeBlankSlotsInStage(stage3Root);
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
                    dialogSpeakerText.text = "[거점: 기억 수리점 공방]";
                    dialogBodyText.text = "기억 수리점에 손님들이 찾아왔습니다!\n• 왼쪽: Ep.1 노신부(빛바래지 않는 멜로디)  |  중앙: Ep.2 중년 여성(지우고 싶었던 후회)  |  오른쪽: Ep.3 기억 수리공의 방";
                }
                else if (inStg1)
                {
                    dialogSpeakerText.text = "[Ep.1 빛바래지 않는 멜로디 — 노신부의 낡은 목공방]";
                    dialogBodyText.text = "악보가 나뒹구는 낡은 목공방에서 흩어진 [음표·도구 조각 1, 2, 3]을 모아, 랜덤으로 비어 있는 배경 3곳을 복원하세요!\n배경이 복원되면 노신부가 처음 음악을 사랑했던 과거의 기억과 최종 퍼즐 제단이 열립니다.";
                }
                else if (inStg2)
                {
                    dialogSpeakerText.text = "[Ep.2 지우고 싶었던 후회 — 비 내리는 골목과 카페]";
                    dialogBodyText.text = "비 내리는 골목과 추억의 카페에서 [찢어진 편지 조각 1, 2, 3]을 모아, 랜덤으로 비어 있는 배경 3곳을 복원하세요!\n배경이 복원되면 친구의 진심 어린 용서가 담긴 과거의 기억과 최종 퍼즐 제단이 열립니다.";
                }
                else if (inStg3)
                {
                    dialogSpeakerText.text = "[Ep.3 기억 수리공의 방 — 초현실적 무의식의 공간]";
                    dialogBodyText.text = "모든 에피소드의 파편이 떠다니는 무의식의 공간입니다! [기억 파편 1, 2, 3]을 모아 비어진 배경 3곳을 복원하고,\n과거 기억 수리점을 열게 된 결정적 사건의 진실을 마주하세요.";
                }
            }

            RefreshHUD();
            HandleTargetChanged(InteractionManager.Instance != null ? InteractionManager.Instance.CurrentTarget : null);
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
                    headerTitleText.text = "[거점: 기억 수리점 공방] 손님과 대화하거나 작업대 포털(Ep.1 / Ep.2 / Ep.3)로 입장하세요!";
                }
                else
                {
                    headerTitleText.text = allCleared
                        ? $"★ [{stageTitle} — 모든 기억 수리 완료!] 귀환 포털로 수리점 공방에 복귀하세요!"
                        : mapDone
                            ? $"★ [{stageTitle} — 배경 복원 완료!] 맵 위쪽의 과거 기억 3곳을 본 뒤 [기억 수리 제단]을 조사하세요!"
                            : $"[{stageTitle}] 맵을 탐색해 기억조각 1, 2, 3을 모아 비어진 배경({filled}/{total})을 복원하세요!";
                }
            }

            if (inventoryStatusText != null)
            {
                List<string> clues = StorySaveManager.Instance != null
                    ? StorySaveManager.Instance.CurrentSaveData.collectedClueIds
                    : new List<string>();

                string prefix = $"EP{stg}_FRAG_";
                bool has1 = clues.Contains(prefix + "01");
                bool has2 = clues.Contains(prefix + "02");
                bool has3 = clues.Contains(prefix + "03");

                System.Text.StringBuilder sb = new System.Text.StringBuilder();
                sb.AppendLine(inShop ? "<b>[위치: 기억 수리점 대공방]</b>" : $"<b>[위치: {stageTitle}]</b>");
                sb.AppendLine();
                sb.AppendLine($"<b>[Ep.{stg} 기억조각 인벤토리]</b>");
                sb.AppendLine(has1 ? "<color=#FFE066>■ 기억조각 1 (보유)</color>" : "<color=#778899>□ 기억조각 1 (미획득)</color>");
                sb.AppendLine(has2 ? "<color=#66FF99>■ 기억조각 2 (보유)</color>" : "<color=#778899>□ 기억조각 2 (미획득)</color>");
                sb.AppendLine(has3 ? "<color=#FF88EE>■ 기억조각 3 (보유)</color>" : "<color=#778899>□ 기억조각 3 (미획득)</color>");
                sb.AppendLine();
                sb.AppendLine($"<b>[Ep.{stg} 3대 퍼즐 진행도]</b>");
                sb.AppendLine(mapDone
                    ? $"<color=#55FF88>✔ ③ 배경 공간 복원 ({filled}/{total})</color>"
                    : $"<color=#FFD166>▶ ③ 배경 공간 복원 ({filled}/{total})</color>");
                sb.AppendLine(orderDone
                    ? "<color=#55FF88>✔ ① 기억 순서 맞추기</color>"
                    : "<color=#AABBCC>□ ① 기억 순서 맞추기</color>");
                sb.AppendLine(contradictionDone
                    ? "<color=#55FF88>✔ ② 잘못된 기억 찾기</color>"
                    : "<color=#AABBCC>□ ② 잘못된 기억 찾기</color>");

                sb.AppendLine();
                sb.AppendLine("<b>[전체 에피소드 클리어 현황]</b>");
                bool c1 = PuzzleManager.Instance != null && PuzzleManager.Instance.IsStageFullyRepaired(1);
                bool c2 = PuzzleManager.Instance != null && PuzzleManager.Instance.IsStageFullyRepaired(2);
                bool c3 = PuzzleManager.Instance != null && PuzzleManager.Instance.IsStageFullyRepaired(3);
                sb.AppendLine(c1 ? "<color=#55FF88>★ Ep.1 노신부(멜로디) 완료</color>" : "• Ep.1 노신부 (진행중)");
                sb.AppendLine(c2 ? "<color=#55FF88>★ Ep.2 중년 여성(후회) 완료</color>" : "• Ep.2 중년 여성 (진행중)");
                sb.AppendLine(c3 ? "<color=#55FF88>★ Ep.3 기억 수리공 완료</color>" : "• Ep.3 기억 수리공 (진행중)");

                inventoryStatusText.text = sb.ToString();
            }
        }

        private void HandleTargetChanged(InteractableObject target)
        {
            if (promptText == null) return;

            if (target == null)
            {
                bool inShop = currentSpaceId == SpaceRepairShop;
                promptText.text = inShop
                    ? "WASD / 방향키로 대공방을 이동하며 의뢰인(NPC) 또는 작업대 위 포털(회중시계/캔버스/태엽코어)에서 [E / Space]를 누르세요."
                    : "넓어진 맵을 돌아다니며 [기억조각 1~3], [비어진 배경 1~3], [과거의 기억 환영], [기억 수리 제단]에서 [E / Space]를 누르세요.";
                promptText.color = new Color(0.85f, 0.9f, 1f, 1f);
                return;
            }

            if (target.Type == InteractionType.ClueFragment)
            {
                promptText.text = $"▶ [E / Space] '{target.DisplayName}' 줍기";
                promptText.color = new Color(1f, 0.92f, 0.35f, 1f);
            }
            else if (target.Type == InteractionType.MapBlankSlot)
            {
                promptText.text = $"▶ [E / Space] '{target.DisplayName}'에 기억조각 끼워 넣기";
                promptText.color = new Color(0.45f, 0.95f, 1f, 1f);
            }
            else if (target.Type == InteractionType.NPCDialog)
            {
                promptText.text = $"▶ [E / Space] 대화 / 기억 확인 — '{target.DisplayName}'";
                promptText.color = new Color(0.65f, 1f, 0.75f, 1f);
            }
            else if (target.Type == InteractionType.PuzzleTrigger)
            {
                promptText.text = $"▶ [E / Space] 최종 기억 수리 시작 — '{target.DisplayName}'";
                promptText.color = new Color(1f, 0.75f, 0.95f, 1f);
            }
            else if (target.Type == InteractionType.SpacePortal)
            {
                promptText.text = $"▶ [E / Space] 공간 이동 — '{target.DisplayName}'";
                promptText.color = new Color(0.55f, 1f, 0.95f, 1f);
            }
        }

        private void HandleClueCollected(string clueId, string title, string description)
        {
            if (SoundManager.Instance != null) SoundManager.Instance.PlayCluePickup();
            ShowDialogWithTypewriter($"아이템 획득: {title}", $"{description}\n(비어진 배경 칸으로 가서 [E / Space]를 눌러 끼워 넣으세요!)");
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
            string desc1 = stg == 1 ? "첫 소절 음표 조각" : (stg == 2 ? "찢어진 편지 첫 조각" : "빛바랜 음표·목공 파편");
            string desc2 = stg == 1 ? "목공 대패와 도구 조각" : (stg == 2 ? "단골 카페 영수증 조각" : "빗방울 맺힌 편지 파편");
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

            // ShowDialogWithTypewriter를 통해 이전 타이핑 코루틴을 깔끔하게 중단하고 새 안내 문구 출력
            ShowDialogWithTypewriter(
                $"★ [Ep.{stageNum} 퍼즐 ③ 배경 복원 완료] 과거의 기억이 나타났습니다!",
                "비어 있던 배경 3곳이 모두 온전하게 복원되었습니다!\n맵 위쪽의 [과거의 기억 환영 3곳]을 확인한 뒤, [기억 수리 제단]에서 ① 기억 순서 맞추기와 ② 잘못된 기억 찾기를 완료하세요!"
            );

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
            ClearContainer(slotChoiceButtonContainer);

            if (slotChoiceTitleText != null)
            {
                slotChoiceTitleText.text = $"[Ep.{stg} 최종 수리 1/2단계 — ① 기억 순서 맞추기]";
            }
            if (slotChoiceDescText != null)
            {
                slotChoiceDescText.text = "위쪽 광장에서 확인한 과거의 기억 3장면을 시간의 흐름(1 -> 2 -> 3) 순서대로 클릭해 배열하세요.";
            }
            if (slotChoiceResultText != null)
            {
                slotChoiceResultText.text = "현재 배열 순서: (아직 선택되지 않음)";
            }

            if (stg == 1)
            {
                CreateOrderItemButton("STEP_2", "기억 B: 가족의 반대로 음악가의 꿈을 접고 평생 목수로 살아가기로 결심한 날");
                CreateOrderItemButton("STEP_3", "기억 C: 목공방에서 일하는 평생 동안 마음속으로 흥얼거리며 삶을 버티게 해 준 멜로디");
                CreateOrderItemButton("STEP_1", "기억 A: 어린 시절 처음 악기를 만지며 음악을 진심으로 사랑하게 되었던 설레는 순간");
            }
            else if (stg == 2)
            {
                CreateOrderItemButton("STEP_2", "기억 B: 사소한 오해로 크게 다툰 뒤, 비 내리는 골목길에서 서로 등을 돌렸던 날");
                CreateOrderItemButton("STEP_3", "기억 C: 화해를 바랐던 친구가 단골 카페 테이블에 몰래 남겨둔 진심 어린 용서의 편지");
                CreateOrderItemButton("STEP_1", "기억 A: 비 오는 날 아기자기한 단골 카페 창가에서 두 사람이 웃으며 함께 보낸 시절");
            }
            else
            {
                CreateOrderItemButton("STEP_2", "기억 B: 고통을 피하기 위해 스스로를 기억 수리점에 가두고 타인의 기억만 고쳐온 시간");
                CreateOrderItemButton("STEP_3", "기억 C: 손님들의 기억을 복원하며 마침내 자신의 진짜 과거와 마주할 용기를 얻은 순간");
                CreateOrderItemButton("STEP_1", "기억 A: 소중한 사람과의 갑작스러운 이별과 거대한 기억의 사고를 겪었던 결정적 날");
            }

            CreateActionButton(slotChoiceButtonContainer, "↺ 순서 다시 선택하기 (초기화)", () =>
            {
                submittedOrderList.Clear();
                if (slotChoiceResultText != null)
                {
                    slotChoiceResultText.text = "배열이 초기화되었습니다. 시간 순서대로 다시 클릭하세요.";
                }
            }, new Color(0.32f, 0.34f, 0.42f, 0.95f));

            CreateActionButton(slotChoiceButtonContainer, "✔ 1단계: 기억 순서 정답 검증하기", () =>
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
                    slotChoiceResultText.text = "<color=#FF6666>✕ 시간 순서가 맞지 않습니다! (기억 A -> 기억 B -> 기억 C 순서로 배열해 보세요)</color>";
                }
            }, new Color(0.18f, 0.55f, 0.36f, 1f));

            CreateActionButton(slotChoiceButtonContainer, "✕ 닫기", CloseSlotChoicePanel, new Color(0.45f, 0.25f, 0.25f, 1f));
        }

        private void CreateOrderItemButton(string itemId, string label)
        {
            CreateActionButton(slotChoiceButtonContainer, $"＋ {label}", () =>
            {
                if (!submittedOrderList.Contains(itemId))
                {
                    submittedOrderList.Add(itemId);
                    if (slotChoiceResultText != null)
                    {
                        slotChoiceResultText.text = $"현재 배열 순서 ({submittedOrderList.Count}/3): " + string.Join(" → ", submittedOrderList);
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
                slotChoiceTitleText.text = $"★ 1단계 성공! → [Ep.{stg} 최종 수리 2/2단계 — ② 잘못된 기억(모순) 찾기]";
            }
            if (slotChoiceDescText != null)
            {
                slotChoiceDescText.text = "의뢰인이 수리점에서 말했던 진술 중, 방금 확인한 과거의 진실과 모순되는 '잘못된 기억'을 지목하세요!";
            }
            if (slotChoiceResultText != null)
            {
                slotChoiceResultText.text = "<color=#55FF88>✔ 기억 시간 순서 배열 완료!</color> 아래 진술 중 잘못된 기억(모순)을 선택하세요.";
            }

            string stmtTrue = stg == 1
                ? "진술 ①: \"젊은 시절 음악가를 꿈꿨지만 가족의 반대로 평생 목수로 살아왔네.\""
                : stg == 2
                    ? "진술 ①: \"비 오는 날이면 친구와 함께 단골 카페 창가에서 자주 시간을 보냈어요.\""
                    : "진술 ①: \"나는 타인의 부서진 기억을 고치며 이 기억 수리점을 운영해 왔어.\"";

            string stmtFalse = stg == 1
                ? "진술 ②: \"음악을 포기한 뒤로 그 노래는 내 삶에서 아무 의미 없이 완전히 사라져 버렸어.\""
                : stg == 2
                    ? "진술 ②: \"친구는 끝까지 나를 원망하며 떠났으니, 이 기억은 아예 지워버려야만 해요.\""
                    : "진술 ②: \"나는 과거도 상처도 없는, 그저 타인의 기억을 구경하는 관찰자일 뿐이야.\"";

            CreateActionButton(slotChoiceButtonContainer, stmtTrue, () =>
            {
                selectedStatementId = "STMT_TRUE";
                if (slotChoiceResultText != null)
                {
                    slotChoiceResultText.text = "선택한 진술: 진술 ① — 이 진술이 과거의 기억과 모순될까요?";
                }
            }, new Color(0.22f, 0.32f, 0.48f, 0.95f));

            CreateActionButton(slotChoiceButtonContainer, stmtFalse, () =>
            {
                selectedStatementId = "STMT_CONTRADICTION";
                if (slotChoiceResultText != null)
                {
                    slotChoiceResultText.text = "선택한 진술: 진술 ② (과거의 기억 C와 정면으로 모순되는 거짓 기억!)";
                }
            }, new Color(0.22f, 0.32f, 0.48f, 0.95f));

            CreateActionButton(slotChoiceButtonContainer, "✔ 2단계: 잘못된 기억(모순) 정답 검증 및 기억 수리 완료!", () =>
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
                    slotChoiceResultText.text = "<color=#FF6666>✕ 선택한 진술은 모순이 아닙니다! 과거의 기억과 충돌하는 '진술 ②'를 지목해 보세요.</color>";
                }
            }, new Color(0.18f, 0.55f, 0.36f, 1f));

            CreateActionButton(slotChoiceButtonContainer, "✕ 닫기", CloseSlotChoicePanel, new Color(0.45f, 0.25f, 0.25f, 1f));
        }

        private void BuildEpisodeCompletedStageUI(int stg)
        {
            ClearContainer(slotChoiceButtonContainer);

            string epName = stg == 1 ? "Ep.1 빛바래지 않는 멜로디 (노신부)" : (stg == 2 ? "Ep.2 지우고 싶었던 후회 (중년 여성)" : "Ep.3 기억 수리공의 방 (주인공)");
            if (slotChoiceTitleText != null)
            {
                slotChoiceTitleText.text = $"★★★ {epName} — 모든 기억 수리 완료! ★★★";
            }
            if (slotChoiceDescText != null)
            {
                slotChoiceDescText.text = "③ 배경 공간 복원 -> ① 기억 시간 순서 맞추기 -> ② 잘못된 기억(모순) 찾기를 모두 해결했습니다!";
            }
            if (slotChoiceResultText != null)
            {
                slotChoiceResultText.text = "<color=#55FF88>이제 '기억 수리점 대공방'으로 돌아가 의뢰인에게 수리 결과를 전하거나 다음 스테이지로 이동하세요!</color>";
            }

            if (stg == 3)
            {
                CreateActionButton(slotChoiceButtonContainer, "★ 최종 엔딩 크레딧 보기", () =>
                {
                    CloseSlotChoicePanel();
                    ShowEndingCredits();
                }, new Color(0.52f, 0.32f, 0.68f, 1f));
            }

            CreateActionButton(slotChoiceButtonContainer, "★ 기억 수리점 공방으로 귀환하기", () =>
            {
                CloseSlotChoicePanel();
                EnterRepairShop();
            }, new Color(0.20f, 0.58f, 0.40f, 1f));

            CreateActionButton(slotChoiceButtonContainer, "✕ 창 닫고 완성된 맵 더 둘러보기", CloseSlotChoicePanel, new Color(0.35f, 0.38f, 0.48f, 1f));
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
            txt.color = Color.white;
        }
    }
}
