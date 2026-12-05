#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FragmentRPG.EditorTools
{
    /// <summary>
    /// 확장된 맵 크기(18 x 13 월드 유닛)와 스테이지별 고유 고해상도 2D 아트 배경
    /// (거점 대공방 / Ep.1 시계탑 대광장 / Ep.2 달빛 화실 대정원 / Ep.3 별빛 기억 대성소)을
    /// 자동 생성 및 배치하는 에디터 빌더.
    /// </summary>
    [InitializeOnLoad]
    public static class Editor_RoomBuilder
    {
        private const string SpriteFolder = "Assets/Resources/GeneratedSprites";
        private const string AutoBuildKey = "FragmentRPG_AntiqueUI_v20";

        static Editor_RoomBuilder()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                if (!SessionState.GetBool(AutoBuildKey, false))
                {
                    SessionState.SetBool(AutoBuildKey, true);
                    BuildDefaultRoomSceneInternal();
                }
            };
        }

        [MenuItem("Fragment RPG/1. 기본 씬 오브젝트 자동 생성", false, 1)]
        public static void BuildDefaultRoomScene()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("[Editor_RoomBuilder] 플레이 모드를 먼저 종료한 뒤 실행해 주세요.");
                return;
            }
            BuildDefaultRoomSceneInternal();
        }

        [MenuItem("Fragment RPG/2. GitHub 업로드 (Push) 실행", false, 2)]
        public static void PushToGitHubFromEditor()
        {
            UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();
            AssetDatabase.SaveAssets();
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = $"/k cd /d \"{projectRoot}\" && echo [Fragment RPG] Staging, committing, and pushing to GitHub... && git add . && (git commit -m \"Update Fragment RPG project\" || echo No new changes to commit) && git push -u origin main --force",
                UseShellExecute = true
            });
        }

        [MenuItem("Fragment RPG/3. 시현용 게임(.exe) 빌드", false, 3)]
        public static void BuildWindowsDemoFromMenu()
        {
            BuildWindowsDemoInternal(true);
        }

        public static void BuildWindowsDemoBatch()
        {
            BuildWindowsDemoInternal(false);
        }

        private static void BuildWindowsDemoInternal(bool revealInFinder)
        {
            // 최신 씬/UI를 먼저 자동 생성 및 저장
            BuildDefaultRoomSceneInternal();
            UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();
            AssetDatabase.SaveAssets();

            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string buildDir = Path.Combine(projectRoot, "Builds", "FragmentRPG_Demo");
            if (!Directory.Exists(buildDir))
            {
                Directory.CreateDirectory(buildDir);
            }
            string exePath = Path.Combine(buildDir, "FragmentRPG.exe");

            PlayerSettings.productName = "FragmentRPG";
            PlayerSettings.companyName = "Team ReCall";
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;

            BuildPlayerOptions opts = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/SampleScene.unity" },
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            UnityEditor.Build.Reporting.BuildReport report = BuildPipeline.BuildPlayer(opts);
            if (report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
            {
                Debug.Log($"[FragmentRPG] Windows 시현용 빌드 성공: {exePath} ({report.summary.totalSize / (1024 * 1024)} MB)");
                if (revealInFinder)
                {
                    EditorUtility.RevealInFinder(exePath);
                }
            }
            else
            {
                Debug.LogError($"[FragmentRPG] 빌드 실패: {report.summary.result}");
                if (!revealInFinder)
                {
                    EditorApplication.Exit(1);
                }
            }
        }

        private static void BuildDefaultRoomSceneInternal()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            EnsureRichArtSprites();

            Sprite repairShopBg = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteFolder}/Spr_RepairShop_2DRPG.png");
            Sprite stage1Bg = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteFolder}/Spr_Map1_LivingRoom_Art.png");
            Sprite stage2Bg = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteFolder}/Spr_Map2_SubwayStation.png");
            Sprite stage3Bg = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteFolder}/Spr_Map3_MemoryFusion_Art.png");

            Sprite voidSlotSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteFolder}/Spr_VoidSlot.png");
            // null을 전달하면 복원 시 가림막이 사라지며 아래의 실제 2D RPG 맵 배경이 이음새 없이 완벽히 드러납니다!
            Sprite restoredLeftSprite = null;
            Sprite restoredCenterSprite = null;
            Sprite restoredRightSprite = null;

            Sprite puzzlePieceSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteFolder}/Spr_PuzzlePiece.png");
            Sprite charSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteFolder}/Spr_Character.png");
            Sprite clocktowerSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteFolder}/Spr_Clocktower.png");
            Sprite treeSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteFolder}/Spr_Tree.png");
            Sprite lampSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteFolder}/Spr_StreetLamp.png");
            Sprite fountainSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteFolder}/Spr_Fountain_HQ.png");
            Sprite easelSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteFolder}/Spr_Easel_HQ.png");

            if (Camera.main != null)
            {
                Camera.main.orthographic = true;
                Camera.main.orthographicSize = 4.6f; // 넓어진 맵을 카메라가 부드럽게 추적하도록 설정
                Camera.main.backgroundColor = new Color(0.04f, 0.05f, 0.09f, 1f);
                Camera.main.transform.position = new Vector3(0.3f, -1.2f, -10f);
            }

            ClearSceneExceptMainCamera();

            // 1. 매니저 그룹
            GameObject managerRoot = new GameObject("@Managers");
            Undo.RegisterCreatedObjectUndo(managerRoot, "Create @Managers");

            InteractionManager interactionMgr = managerRoot.AddComponent<InteractionManager>();
            managerRoot.AddComponent<PuzzleManager>();
            managerRoot.AddComponent<StorySaveManager>();
            managerRoot.AddComponent<SoundManager>();
            FragmentUIManager uiMgr = managerRoot.AddComponent<FragmentUIManager>();

            // 2. 플레이어 생성
            GameObject playerObj = new GameObject("Player");
            Undo.RegisterCreatedObjectUndo(playerObj, "Create Player");
            playerObj.transform.position = new Vector3(1.2f, -2.6f, 0f);
            playerObj.tag = "Player";

            SpriteRenderer playerSprite = playerObj.AddComponent<SpriteRenderer>();
            playerSprite.sprite = charSprite;
            playerSprite.color = new Color(0.45f, 0.90f, 1.0f, 1.0f);
            playerSprite.sortingOrder = 20;

            Rigidbody2D rb = playerObj.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            BoxCollider2D playerCollider = playerObj.AddComponent<BoxCollider2D>();
            playerCollider.size = new Vector2(0.65f, 0.65f);

            playerObj.AddComponent<PlayerController>();
            CreateWorldLabel(playerObj.transform, "수리공", new Vector3(0f, 0.72f, 0f), new Color(0.55f, 0.95f, 1f, 1f), 0.062f);
            interactionMgr.SetPlayerTransform(playerObj.transform);

            // 3. 거점 공간: 넓어진 『기억 수리점 대공방 (RepairShop_Space)』 (16.0 x 11.33 월드 유닛)
            GameObject repairShopRoot = BuildGrandRepairShopSpace(
                repairShopBg,
                charSprite,
                puzzlePieceSprite,
                lampSprite,
                easelSprite
            );

            // 4. Stage 1 (Ep.1 시계공의 황혼 시계탑 대광장 — 18.0 x 13.0 월드 유닛)
            GameObject stage1Root = BuildExpandedStageMap(
                1,
                "Stage1_ClockTown_Space",
                stage1Bg,
                clocktowerSprite,
                fountainSprite,
                treeSprite,
                lampSprite,
                voidSlotSprite,
                restoredLeftSprite,
                restoredCenterSprite,
                restoredRightSprite,
                puzzlePieceSprite,
                charSprite,
                out GameObject pastMemoryStage1,
                out SpriteRenderer stage1FloorSr
            );

            // 5. Stage 2 (Ep.2 화가의 달빛 아틀리에 대정원 — 18.0 x 13.0 월드 유닛)
            GameObject stage2Root = BuildExpandedStageMap(
                2,
                "Stage2_AtelierGarden_Space",
                stage2Bg,
                easelSprite,
                fountainSprite,
                treeSprite,
                lampSprite,
                voidSlotSprite,
                restoredLeftSprite,
                restoredCenterSprite,
                restoredRightSprite,
                puzzlePieceSprite,
                charSprite,
                out GameObject pastMemoryStage2,
                out _
            );

            // 6. Stage 3 (Ep.3 수리공의 별빛 기억 대성소 — 18.0 x 13.0 월드 유닛)
            GameObject stage3Root = BuildExpandedStageMap(
                3,
                "Stage3_MemorySanctuary_Space",
                stage3Bg,
                clocktowerSprite,
                fountainSprite,
                treeSprite,
                lampSprite,
                voidSlotSprite,
                restoredLeftSprite,
                restoredCenterSprite,
                restoredRightSprite,
                puzzlePieceSprite,
                charSprite,
                out GameObject pastMemoryStage3,
                out _
            );

            repairShopRoot.SetActive(true);
            stage1Root.SetActive(false);
            stage2Root.SetActive(false);
            stage3Root.SetActive(false);

            // 7. 인게임 UI Canvas 생성
            BuildMultiStageUICanvas(
                uiMgr,
                repairShopRoot,
                stage1Root,
                stage2Root,
                stage3Root,
                pastMemoryStage1,
                pastMemoryStage2,
                pastMemoryStage3,
                stage1FloorSr
            );

            Selection.activeGameObject = playerObj;
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();

            Debug.Log("[Editor_RoomBuilder] ★ 넓어진 맵(18x13) + 부드러운 카메라 추적 + 스테이지 1~3 고해상도 배경 생성이 완료되었습니다!");
        }

        private static void ClearSceneExceptMainCamera()
        {
            Scene activeScene = SceneManager.GetActiveScene();
            if (!activeScene.IsValid()) return;

            GameObject[] roots = activeScene.GetRootGameObjects();
            for (int i = roots.Length - 1; i >= 0; i--)
            {
                GameObject go = roots[i];
                if (go == null) continue;
                if (go.GetComponent<Camera>() != null || go.name == "Main Camera") continue;
                Object.DestroyImmediate(go);
            }
        }

        /// <summary>
        /// 거점: 넓어진 『기억 수리점 대공방 (16.0 x 11.33 월드 유닛)』
        /// 좌측(Ep.1 시계공), 중앙(Ep.2 화가), 우측(Ep.3 수리공의 잔향) 3개 의뢰 구역과 포털을 배치합니다.
        /// </summary>
        private static GameObject BuildGrandRepairShopSpace(
            Sprite shopBgSprite,
            Sprite charSprite,
            Sprite portalSprite,
            Sprite lampSprite,
            Sprite easelSprite)
        {
            GameObject shopRoot = new GameObject("RepairShop_Space");
            Undo.RegisterCreatedObjectUndo(shopRoot, "Create RepairShop_Space");

            GameObject shopBg = new GameObject("GrandRepairShopInterior");
            shopBg.transform.SetParent(shopRoot.transform, false);
            shopBg.transform.position = new Vector3(1.2f, 0.0f, 0f);
            SpriteRenderer bgSr = shopBg.AddComponent<SpriteRenderer>();
            bgSr.sprite = shopBgSprite;
            bgSr.sortingOrder = -10;
            FitSpriteToWorldSize(shopBg.transform, shopBgSprite, 16.0f, 11.33f);

            Sprite sprOldPriest = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteFolder}/Spr_NPC_OldPriest.png") ?? charSprite;
            Sprite sprWoman = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteFolder}/Spr_NPC_Woman.png") ?? charSprite;
            Sprite sprInnerVoice = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteFolder}/Spr_NPC_InnerVoice.png") ?? charSprite;
            Sprite sprMusicSheet = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteFolder}/Spr_Item_MusicSheet.png") ?? portalSprite;
            Sprite sprTornLetter = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteFolder}/Spr_Item_TornLetter.png") ?? portalSprite;
            Sprite sprRiftKey = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteFolder}/Spr_Item_RiftKey.png") ?? portalSprite;

            // [좌측 의뢰 구역] Ep.1 첫 번째 손님: 노신부 (빛바래지 않는 멜로디)
            CreateShopClientNPC(
                shopRoot.transform,
                "NPC_Client_OldPriest",
                new Vector3(-4.2f, 0.7f, 0f),
                "NPC_SHOP_EP1",
                "노신부",
                Color.white,
                sprOldPriest,
                new string[]
                {
                    "\"젊은 시절 음악가를 꿈꿨지만 가족의 반대로 포기하고 평생 목수로 살아왔네.\"",
                    "\"최근 들어 내가 젊은 날 가장 아꼈던 악보의 멜로디가 전혀 기억나질 않아... 그 노래는 내 삶에서 완전히 사라져 버린 걸까?\"",
                    "\"옆 작업대의 [낡은 악보]를 통해 내 집 거실 기억 속으로 들어가 그 멜로디를 다시 찾아주게.\""
                },
                new string[]
                {
                    "\"아... 바로 이 멜로디야! 어린 시절 집 거실에서 처음 음악을 사랑하게 되었던 그 순간이 떠올랐네!\"",
                    "\"비록 직업으로 삼진 못했지만, 이 노래가 평생 목수로 살아온 내 삶을 지탱해 준 원동력이었어. 따뜻한 위로를 주어서 고맙네.\""
                }
            );

            CreatePortalObject(
                shopRoot.transform,
                "Portal_Stage1_Melody",
                new Vector3(-2.3f, 0.7f, 0f),
                "PORTAL_STAGE_1",
                "낡은 악보",
                FragmentUIManager.SpaceStage1,
                Color.white,
                sprMusicSheet
            );

            // [중앙 의뢰 구역] Ep.2 두 번째 손님: 중년 여성 (지우고 싶었던 후회 — 지하철)
            CreateShopClientNPC(
                shopRoot.transform,
                "NPC_Client_Woman",
                new Vector3(0.3f, 0.7f, 0f),
                "NPC_SHOP_EP2",
                "중년 여성",
                Color.white,
                sprWoman,
                new string[]
                {
                    "\"과거 친구와 사소한 오해로 다툰 뒤, 지하철역에서 등을 돌린 채 끝내 화해하지 못하고 친구가 세상을 떠났어요.\"",
                    "\"친구는 끝까지 나를 원망하며 떠났을 거예요... 평생 죄책감에 시달리느니 이 기억을 아예 지워버리고 싶어요.\"",
                    "\"옆 작업대의 [찢어진 편지]를 통해 마지막으로 헤어졌던 지하철역 기억 속으로 들어가 주세요.\""
                },
                new string[]
                {
                    "\"친구가 지하철역 벤치에 남긴 진심 어린 용서의 편지... 나를 원망한 게 아니었군요.\"",
                    "\"이제 아픔을 지우는 대신 슬픔을 안고 앞으로 나아가는 법을 배워볼게요. 마음의 짐을 덜어주셔서 정말 감사합니다.\""
                }
            );

            CreatePortalObject(
                shopRoot.transform,
                "Portal_Stage2_Regret",
                new Vector3(2.1f, 0.7f, 0f),
                "PORTAL_STAGE_2",
                "찢어진 편지",
                FragmentUIManager.SpaceStage2,
                Color.white,
                sprTornLetter
            );

            // [우측 의뢰 구역] Ep.3 기억 수리공의 방 (주인공 자신의 이야기)
            CreateShopClientNPC(
                shopRoot.transform,
                "NPC_Client_InnerVoice",
                new Vector3(4.6f, 0.7f, 0f),
                "NPC_SHOP_EP3",
                "내면의 목소리",
                Color.white,
                sprInnerVoice,
                new string[]
                {
                    "\"앞선 두 손님의 기억을 고치는 동안, 네 기억 깊은 곳에서 정체 모를 균열과 오류가 발생하기 시작했다.\"",
                    "\"사실 너는 과거 자신의 거대한 기억의 사고를 치유하기 위해 스스로를 가두고 이 수리점을 운영해 온 인물이야.\"",
                    "\"오른쪽 작업대의 [균열의 열쇠]를 조사해 무의식의 공간(기억 수리공의 방)으로 들어가 네 진짜 과거를 마주해라.\""
                },
                new string[]
                {
                    "\"가장 아프고도 소중했던 나의 진짜 과거를 이제야 온전히 복원해 냈어.\"",
                    "\"상처를 회복한 지금, 비로소 진짜 기억 수리점의 주인이 되어 찾아올 다음 손님을 맞이할 준비가 되었어. (Thank you for playing Fragment RPG!)\""
                }
            );

            CreatePortalObject(
                shopRoot.transform,
                "Portal_Stage3_Room",
                new Vector3(6.4f, 0.7f, 0f),
                "PORTAL_STAGE_3",
                "균열의 열쇠",
                FragmentUIManager.SpaceStage3,
                Color.white,
                sprRiftKey
            );

            // 대공방 외곽 벽 콜라이더 (16.0 x 11.33 월드 유닛)
            CreateInvisibleWall(shopRoot.transform, "ShopBound_Top", new Vector3(1.2f, 5.2f, 0f), new Vector2(16.0f, 0.6f));
            CreateInvisibleWall(shopRoot.transform, "ShopBound_Bottom", new Vector3(1.2f, -5.2f, 0f), new Vector2(16.0f, 0.6f));
            CreateInvisibleWall(shopRoot.transform, "ShopBound_Left", new Vector3(-6.5f, 0f, 0f), new Vector2(0.6f, 11.2f));
            CreateInvisibleWall(shopRoot.transform, "ShopBound_Right", new Vector3(8.9f, 0f, 0f), new Vector2(0.6f, 11.2f));

            return shopRoot;
        }

        private static void CreateShopClientNPC(
            Transform parent,
            string objectName,
            Vector3 pos,
            string npcId,
            string displayName,
            Color tintColor,
            Sprite charSprite,
            string[] lines,
            string[] clearedLines)
        {
            GameObject npcObj = new GameObject(objectName);
            npcObj.transform.SetParent(parent, false);
            npcObj.transform.position = pos;

            SpriteRenderer sr = npcObj.AddComponent<SpriteRenderer>();
            sr.sprite = charSprite;
            sr.color = tintColor;
            sr.sortingOrder = 12;

            CircleCollider2D col = npcObj.AddComponent<CircleCollider2D>();
            col.isTrigger = false;
            col.radius = 0.48f;

            InteractableObject interact = npcObj.AddComponent<InteractableObject>();
            interact.SetupNPC(npcId, displayName, "DLG_" + npcId, lines, clearedLines);

            CreateWorldLabel(npcObj.transform, $"★ {displayName}", new Vector3(0f, 0.78f, 0f), tintColor, 0.06f);
        }

        /// <summary>
        /// 확장된 스테이지 맵(18.0 x 13.0 월드 유닛, 864 x 624 px)을 구축합니다.
        /// </summary>
        private static GameObject BuildExpandedStageMap(
            int stageNum,
            string rootName,
            Sprite stageBgSprite,
            Sprite centerMonumentSprite,
            Sprite fountainSprite,
            Sprite treeSprite,
            Sprite lampSprite,
            Sprite voidSlotSprite,
            Sprite restoredLeftSprite,
            Sprite restoredCenterSprite,
            Sprite restoredRightSprite,
            Sprite puzzlePieceSprite,
            Sprite charSprite,
            out GameObject pastMemoryRoot,
            out SpriteRenderer mapFloorSr)
        {
            GameObject stageRoot = new GameObject(rootName);
            Undo.RegisterCreatedObjectUndo(stageRoot, $"Create {rootName}");

            GameObject envRoot = new GameObject("StageEnvironment");
            envRoot.transform.SetParent(stageRoot.transform, false);

            // 1. 고해상도 핸드페인팅 18.0 x 13.0 대형 배경 일러스트 캔버스
            GameObject mapCanvas = new GameObject("StageBackgroundCanvas");
            mapCanvas.transform.SetParent(envRoot.transform, false);
            mapCanvas.transform.position = new Vector3(1.2f, 0.0f, 0f);
            mapFloorSr = mapCanvas.AddComponent<SpriteRenderer>();
            mapFloorSr.sprite = stageBgSprite;
            mapFloorSr.color = Color.white;
            mapFloorSr.sortingOrder = -10;
            FitSpriteToWorldSize(mapCanvas.transform, stageBgSprite, 18.0f, 13.0f);

            // 5. 외곽 경계 벽 콜라이더 (18.0 x 12.0 월드 유닛 — 맵 전체를 자유롭게 이동하며 랜덤 빈 배경 3곳을 탐색!)
            CreateInvisibleWall(envRoot.transform, "Bound_Top", new Vector3(1.2f, 5.6f, 0f), new Vector2(18.0f, 0.5f));
            CreateInvisibleWall(envRoot.transform, "Bound_Bottom", new Vector3(1.2f, -5.6f, 0f), new Vector2(18.0f, 0.5f));
            CreateInvisibleWall(envRoot.transform, "Bound_Left", new Vector3(-7.4f, 0f, 0f), new Vector2(0.5f, 12.0f));
            CreateInvisibleWall(envRoot.transform, "Bound_Right", new Vector3(9.8f, 0f, 0f), new Vector2(0.5f, 12.0f));

            // 6 & 7. Ep.1(집 거실)은 소파를 가리지 않고 '탁자 위 악보(클릭 시 팝업)' + '맵 곳곳 흩어진 악보 종이 6장(랜덤 3개 진짜 조각)'으로 구성!
            string prefix = $"EP{stageNum}_";
            GameObject clueParent = new GameObject("ClueFragments");
            clueParent.transform.SetParent(stageRoot.transform, false);

            if (stageNum == 1)
            {
                Sprite sheetItemSpr = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteFolder}/Spr_Item_MusicSheet.png") ?? puzzlePieceSprite;

                // 거실 중앙 커피 테이블 위의 '탁자 위 악보' (마우스 클릭 또는 E/Space로 대형 악보 팝업 열기!)
                GameObject tableSheetObj = new GameObject("TableMusicSheet");
                tableSheetObj.transform.SetParent(stageRoot.transform, false);
                tableSheetObj.transform.position = new Vector3(1.1f, -1.15f, 0f);
                tableSheetObj.transform.localScale = new Vector3(1.05f, 1.05f, 1f);

                SpriteRenderer tsSr = tableSheetObj.AddComponent<SpriteRenderer>();
                tsSr.sprite = sheetItemSpr;
                tsSr.color = new Color(1f, 0.96f, 0.80f, 1f);
                tsSr.sortingOrder = 11;

                BoxCollider2D tsCol = tableSheetObj.AddComponent<BoxCollider2D>();
                tsCol.isTrigger = true;
                tsCol.size = new Vector2(1.1f, 1.1f);

                InteractableObject tsIo = tableSheetObj.AddComponent<InteractableObject>();
                tsIo.SetupMusicSheetTable("EP1_TABLE_SHEET", "탁자 위 악보");
                CreateWorldLabel(tableSheetObj.transform, "♪ 탁자 위 악보\n(클릭 / E)", new Vector3(0f, 0.72f, 0f), new Color(1f, 0.92f, 0.45f, 1f), 0.06f);

                // 거실 곳곳에 흩어진 악보 종이 6장 (매 판 시작 시 랜덤 3장이 진짜 악보 조각 1, 2, 3!)
                Vector3[] paperSpots = new Vector3[]
                {
                    new Vector3(-5.2f,  1.8f, 0f),  // 왼쪽 창가 아래
                    new Vector3(-5.0f, -3.5f, 0f),  // 좌측 하단 구석
                    new Vector3(-1.4f, -4.4f, 0f),  // 소파 아래쪽 마루
                    new Vector3( 4.2f, -4.3f, 0f),  // 현관 왼쪽 마루
                    new Vector3( 6.8f, -1.2f, 0f),  // 우측 마루
                    new Vector3( 6.2f,  1.8f, 0f)   // 오른쪽 책장 앞
                };

                for (int i = 0; i < paperSpots.Length; i++)
                {
                    CreateClueObject(
                        clueParent.transform,
                        $"SheetPaper_{i + 1:00}",
                        paperSpots[i],
                        $"{prefix}FRAG_{(i % 3) + 1:00}",
                        "악보 종이",
                        "거실에 흩어져 있던 낡은 악보 종이입니다.",
                        Color.white,
                        sheetItemSpr
                    );
                }
            }
            else
            {
                string boardPath = stageNum == 2 ? $"{SpriteFolder}/Spr_Board_Letter.png" : $"{SpriteFolder}/Spr_Board_MemoryTablet.png";
                Sprite boardSprite = AssetDatabase.LoadAssetAtPath<Sprite>(boardPath);
                if (boardSprite != null)
                {
                    GameObject boardObj = new GameObject("CenterPuzzleBoard");
                    boardObj.transform.SetParent(stageRoot.transform, false);
                    boardObj.transform.position = new Vector3(1.2f, 0.25f, 0f);
                    SpriteRenderer bSr = boardObj.AddComponent<SpriteRenderer>();
                    bSr.sprite = boardSprite;
                    bSr.sortingOrder = -6;
                    FitSpriteToWorldSize(boardObj.transform, boardSprite, 9.0f, 2.6f);
                }

                GameObject slotsRoot = new GameObject("BackgroundPuzzleSlots");
                slotsRoot.transform.SetParent(stageRoot.transform, false);

                string s1Name = stageNum == 2 ? "빈 편지 1" : "빈 기억 1";
                string s2Name = stageNum == 2 ? "빈 편지 2" : "빈 기억 2";
                string s3Name = stageNum == 2 ? "빈 편지 3" : "빈 기억 3";

                CreateRichBlankSlot(slotsRoot.transform, "BlankSlot_01", new Vector3(-1.65f, 0.25f, 0f), prefix + "SLOT_01", s1Name, $"[{s1Name}]", prefix + "FRAG_01", voidSlotSprite, restoredLeftSprite, null);
                CreateRichBlankSlot(slotsRoot.transform, "BlankSlot_02", new Vector3(1.2f, 0.25f, 0f), prefix + "SLOT_02", s2Name, $"[{s2Name}]", prefix + "FRAG_02", voidSlotSprite, restoredCenterSprite, null);
                CreateRichBlankSlot(slotsRoot.transform, "BlankSlot_03", new Vector3(4.05f, 0.25f, 0f), prefix + "SLOT_03", s3Name, $"[{s3Name}]", prefix + "FRAG_03", voidSlotSprite, restoredRightSprite, null);

                CreateClueObject(clueParent.transform, "Item_MemoryFragment_1", new Vector3(-4.8f, -3.5f, 0f), prefix + "FRAG_01", "기억조각 1", $"{s1Name}에 맞는 첫 번째 조각입니다.", new Color(1.0f, 0.86f, 0.32f, 1.0f), puzzlePieceSprite);
                CreateClueObject(clueParent.transform, "Item_MemoryFragment_2", new Vector3(7.0f, -2.6f, 0f), prefix + "FRAG_02", "기억조각 2", $"{s2Name}에 맞는 두 번째 조각입니다.", new Color(0.45f, 0.98f, 0.65f, 1.0f), puzzlePieceSprite);
                CreateClueObject(clueParent.transform, "Item_MemoryFragment_3", new Vector3(1.2f, -4.8f, 0f), prefix + "FRAG_03", "기억조각 3", $"{s3Name}에 맞는 세 번째 조각입니다.", new Color(1.0f, 0.55f, 0.88f, 1.0f), puzzlePieceSprite);
            }

            // 8. 수리점 귀환 포털
            CreatePortalObject(
                stageRoot.transform,
                "Portal_ReturnToShop",
                new Vector3(7.2f, -4.9f, 0f),
                $"PORTAL_RETURN_EP{stageNum}",
                "수리점 귀환 포털 ([E/Space] 대공방 복귀)",
                FragmentUIManager.SpaceRepairShop,
                new Color(0.45f, 0.95f, 1.0f, 0.95f),
                puzzlePieceSprite
            );

            // 9. 위쪽 광장 '과거의 기억 3장면 & 최종 수리 제단'
            pastMemoryRoot = BuildStagePastMemoryScene(stageRoot.transform, stageNum, charSprite, puzzlePieceSprite);
            pastMemoryRoot.SetActive(false);

            return stageRoot;
        }

        private static void CreateTintedProp(Transform parent, string name, Vector3 pos, Sprite sprite, Color tint, int sortingOrder)
        {
            GameObject prop = new GameObject(name);
            prop.transform.SetParent(parent, false);
            prop.transform.position = pos;
            SpriteRenderer sr = prop.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = tint;
            sr.sortingOrder = sortingOrder;
        }

        private static void CreatePortalObject(
            Transform parent,
            string objectName,
            Vector3 position,
            string portalId,
            string portalLabel,
            string destinationSpaceId,
            Color tintColor,
            Sprite sprite)
        {
            GameObject portalObj = new GameObject(objectName);
            portalObj.transform.SetParent(parent, false);
            portalObj.transform.position = position;
            portalObj.transform.localScale = new Vector3(1.05f, 1.05f, 1f);

            SpriteRenderer sr = portalObj.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = tintColor;
            sr.sortingOrder = 12;

            CircleCollider2D col = portalObj.AddComponent<CircleCollider2D>();
            col.isTrigger = false;
            col.radius = 0.5f;

            InteractableObject interactable = portalObj.AddComponent<InteractableObject>();
            interactable.SetupSpacePortal(portalId, portalLabel, destinationSpaceId);

            CreateWorldLabel(portalObj.transform, $"◆ {portalLabel}", new Vector3(0f, 0.82f, 0f), tintColor, 0.06f);
        }

        private static void CreateEnvironmentProp(Transform parent, string name, Vector3 pos, Sprite sprite, int sortingOrder)
        {
            GameObject prop = new GameObject(name);
            prop.transform.SetParent(parent, false);
            prop.transform.position = pos;
            SpriteRenderer sr = prop.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = sortingOrder;
        }

        private static void CreateInvisibleWall(Transform parent, string name, Vector3 pos, Vector2 size)
        {
            GameObject wall = new GameObject(name);
            wall.transform.SetParent(parent, false);
            wall.transform.position = pos;
            BoxCollider2D col = wall.AddComponent<BoxCollider2D>();
            col.size = size;
        }

        private static void CreateRichBlankSlot(
            Transform parent,
            string objectName,
            Vector3 position,
            string slotId,
            string displayName,
            string shortSlotLabel,
            string requiredClueId,
            Sprite emptyVoidSprite,
            Sprite restoredArtSprite,
            Sprite bonusPropSprite)
        {
            GameObject slotObj = new GameObject(objectName);
            slotObj.transform.SetParent(parent, false);
            slotObj.transform.position = position;
            slotObj.transform.localScale = Vector3.one;

            SpriteRenderer sr = slotObj.AddComponent<SpriteRenderer>();
            sr.sprite = emptyVoidSprite;
            sr.color = Color.white;
            sr.sortingOrder = -5;

            BoxCollider2D col = slotObj.AddComponent<BoxCollider2D>();
            col.isTrigger = false;
            col.size = new Vector2(2.75f, 1.9f);

            GameObject restoredVisual = new GameObject("RestoredBackgroundDetail");
            restoredVisual.transform.SetParent(slotObj.transform, false);
            restoredVisual.transform.localPosition = new Vector3(-0.85f, 0.2f, 0f);
            if (bonusPropSprite != null)
            {
                SpriteRenderer propSr = restoredVisual.AddComponent<SpriteRenderer>();
                propSr.sprite = bonusPropSprite;
                propSr.sortingOrder = 5;
            }
            restoredVisual.SetActive(false);

            InteractableObject interactable = slotObj.AddComponent<InteractableObject>();
            interactable.SetupMapBlankSlot(
                slotId,
                displayName,
                requiredClueId,
                emptyVoidSprite,
                restoredArtSprite,
                Color.white,
                restoredVisual
            );

            CreateWorldLabel(slotObj.transform, shortSlotLabel, Vector3.zero, new Color(1f, 0.78f, 0.78f, 0.95f), 0.065f);
        }

        private static GameObject BuildStagePastMemoryScene(Transform parent, int stageNum, Sprite charSprite, Sprite crystalSprite)
        {
            GameObject memoryRoot = new GameObject("PastMemoryScene");
            memoryRoot.transform.SetParent(parent, false);

            if (stageNum == 1)
            {
                CreateMemoryNPC(
                    memoryRoot.transform,
                    "Memory_Step1",
                    new Vector3(-3.4f, 3.0f, 0f),
                    "EP1_MEM_1",
                    "과거 기억 A [어린 시절의 설렘]",
                    "DLG_EP1_M1",
                    new string[]
                    {
                        "[과거의 기억 A] 어린 시절, 처음 악기를 만지며 음악을 진심으로 사랑하게 되었던 설레는 순간입니다."
                    },
                    new Color(1.0f, 0.88f, 0.42f, 0.95f),
                    charSprite
                );

                CreateMemoryNPC(
                    memoryRoot.transform,
                    "Memory_Step2",
                    new Vector3(5.8f, 3.0f, 0f),
                    "EP1_MEM_2",
                    "과거 기억 B [목공방의 결심]",
                    "DLG_EP1_M2",
                    new string[]
                    {
                        "[과거의 기억 B] 가족의 반대로 음악가의 꿈을 접고, 낡은 목공방 작업대 앞에서 평생 목수로 살아가기로 결심한 날입니다."
                    },
                    new Color(0.65f, 0.95f, 1.0f, 0.95f),
                    charSprite
                );

                CreateMemoryNPC(
                    memoryRoot.transform,
                    "Memory_Step3",
                    new Vector3(-0.8f, 2.5f, 0f),
                    "EP1_MEM_3",
                    "과거 기억 C [빛바래지 않는 멜로디]",
                    "DLG_EP1_M3",
                    new string[]
                    {
                        "[과거의 기억 C] 목수로 살아가는 평생 동안, 노신부는 힘들 때마다 마음속으로 자신의 멜로디를 흥얼거리며 삶을 버텨냈습니다!"
                    },
                    new Color(1.0f, 0.62f, 0.88f, 0.95f),
                    charSprite
                );
            }
            else if (stageNum == 2)
            {
                CreateMemoryNPC(
                    memoryRoot.transform,
                    "Memory_Step1",
                    new Vector3(-3.4f, 3.0f, 0f),
                    "EP2_MEM_1",
                    "과거 기억 A [퇴근길 지하철의 추억]",
                    "DLG_EP2_M1",
                    new string[]
                    {
                        "[과거의 기억 A] 매일 퇴근길 지하철역 승강장에서 만나 웃으며 함께 집으로 돌아가던 행복한 시절입니다."
                    },
                    new Color(1.0f, 0.82f, 0.45f, 0.95f),
                    charSprite
                );

                CreateMemoryNPC(
                    memoryRoot.transform,
                    "Memory_Step2",
                    new Vector3(5.8f, 3.0f, 0f),
                    "EP2_MEM_2",
                    "과거 기억 B [승강장에서의 다툼]",
                    "DLG_EP2_M2",
                    new string[]
                    {
                        "[과거의 기억 B] 사소한 오해로 크게 말다툼을 하고, 지하철역 승강장에서 서로 등을 돌린 채 헤어졌던 날입니다."
                    },
                    new Color(0.75f, 0.65f, 1.0f, 0.95f),
                    charSprite
                );

                CreateMemoryNPC(
                    memoryRoot.transform,
                    "Memory_Step3",
                    new Vector3(-0.8f, 2.5f, 0f),
                    "EP2_MEM_3",
                    "과거 기억 C [벤치 위 용서의 편지]",
                    "DLG_EP2_M3",
                    new string[]
                    {
                        "[과거의 기억 C] 화해하고 싶었던 친구가 지하철역 승강장 벤치에 몰래 남겨둔 '진심 어린 용서의 편지'가 발견되었습니다!"
                    },
                    new Color(0.55f, 0.95f, 1.0f, 0.95f),
                    charSprite
                );
            }
            else
            {
                CreateMemoryNPC(
                    memoryRoot.transform,
                    "Memory_Step1",
                    new Vector3(-3.4f, 3.0f, 0f),
                    "EP3_MEM_1",
                    "과거 기억 A [거대한 기억의 사고]",
                    "DLG_EP3_M1",
                    new string[]
                    {
                        "[과거의 기억 A] 과거 주인공이 겪었던 소중한 사람과의 이별과 거대한 기억의 사고가 일어난 결정적 순간입니다."
                    },
                    new Color(1.0f, 0.90f, 0.45f, 0.95f),
                    charSprite
                );

                CreateMemoryNPC(
                    memoryRoot.transform,
                    "Memory_Step2",
                    new Vector3(5.8f, 3.0f, 0f),
                    "EP3_MEM_2",
                    "과거 기억 B [스스로를 가둔 수리점]",
                    "DLG_EP3_M2",
                    new string[]
                    {
                        "[과거의 기억 B] 아픈 기억을 피하기 위해 주인공은 스스로를 기억 수리점에 가두고 타인의 기억만 수리해 왔습니다."
                    },
                    new Color(0.55f, 0.95f, 1.0f, 0.95f),
                    charSprite
                );

                CreateMemoryNPC(
                    memoryRoot.transform,
                    "Memory_Step3",
                    new Vector3(-0.8f, 2.5f, 0f),
                    "EP3_MEM_3",
                    "과거 기억 C [진짜 주인의 각성]",
                    "DLG_EP3_M3",
                    new string[]
                    {
                        "[과거의 기억 C] 노신부와 중년 여성의 기억을 치유하며, 주인공은 마침내 자신의 가장 아프고 소중한 과거와 마주할 용기를 얻었습니다!"
                    },
                    new Color(1.0f, 0.65f, 0.92f, 0.95f),
                    charSprite
                );
            }

            // 중앙 최종 기억 수리 제단
            GameObject altarObj = new GameObject("Altar_FinalMemoryRepair");
            altarObj.transform.SetParent(memoryRoot.transform, false);
            altarObj.transform.position = new Vector3(2.5f, 2.5f, 0f);
            altarObj.transform.localScale = new Vector3(1.15f, 1.15f, 1f);

            SpriteRenderer altarSr = altarObj.AddComponent<SpriteRenderer>();
            altarSr.sprite = crystalSprite;
            altarSr.color = new Color(0.50f, 1.0f, 0.78f, 1.0f);
            altarSr.sortingOrder = 14;

            CircleCollider2D altarCol = altarObj.AddComponent<CircleCollider2D>();
            altarCol.isTrigger = false;
            altarCol.radius = 0.52f;

            InteractableObject altarInteract = altarObj.AddComponent<InteractableObject>();
            altarInteract.SetupPuzzleTrigger(
                $"ALTAR_EP{stageNum}_FINAL",
                $"Ep.{stageNum} 기억 수리 제단 (① 순서 & ② 모순 퍼즐)",
                $"PUZ_EP{stageNum}_ORDER",
                PuzzleType.ChronologicalOrder
            );

            CreateWorldLabel(altarObj.transform, $"★ [Ep.{stageNum} 기억 수리 제단]\n([E/Space] 최종 수리)", new Vector3(0f, 0.82f, 0f), new Color(0.50f, 1.0f, 0.78f, 1f), 0.062f);

            return memoryRoot;
        }

        private static void CreateClueObject(
            Transform parent,
            string objectName,
            Vector3 position,
            string clueId,
            string title,
            string description,
            Color tintColor,
            Sprite sprite)
        {
            GameObject clueObj = new GameObject(objectName);
            clueObj.transform.SetParent(parent, false);
            clueObj.transform.position = position;
            clueObj.transform.localScale = new Vector3(0.9f, 0.9f, 1f);

            SpriteRenderer sr = clueObj.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = tintColor;
            sr.sortingOrder = 10;

            CircleCollider2D col = clueObj.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.6f;

            InteractableObject interactable = clueObj.AddComponent<InteractableObject>();
            interactable.SetupClue(clueId, title, description);

            CreateWorldLabel(clueObj.transform, title, new Vector3(0f, 0.68f, 0f), tintColor, 0.062f);
        }

        private static void CreateMemoryNPC(
            Transform parent,
            string objectName,
            Vector3 position,
            string npcId,
            string npcName,
            string dialogId,
            string[] lines,
            Color tintColor,
            Sprite sprite)
        {
            GameObject npcObj = new GameObject(objectName);
            npcObj.transform.SetParent(parent, false);
            npcObj.transform.position = position;
            npcObj.transform.localScale = new Vector3(0.95f, 0.95f, 1f);

            SpriteRenderer sr = npcObj.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = tintColor;
            sr.sortingOrder = 12;

            CircleCollider2D col = npcObj.AddComponent<CircleCollider2D>();
            col.isTrigger = false;
            col.radius = 0.45f;

            InteractableObject interactable = npcObj.AddComponent<InteractableObject>();
            interactable.SetupNPC(npcId, npcName, dialogId, lines);

            CreateWorldLabel(npcObj.transform, $"★ {npcName}", new Vector3(0f, 0.75f, 0f), tintColor, 0.06f);
        }

        private static void CreateWorldLabel(Transform parent, string text, Vector3 localOffset, Color color, float worldScale = 0.062f)
        {
            GameObject labelObj = new GameObject("Label");
            labelObj.transform.SetParent(parent, false);
            labelObj.transform.localPosition = localOffset;

            Vector3 lossy = parent.lossyScale;
            float sx = Mathf.Abs(lossy.x) > 0.001f ? worldScale / lossy.x : worldScale;
            float sy = Mathf.Abs(lossy.y) > 0.001f ? worldScale / lossy.y : worldScale;
            labelObj.transform.localScale = new Vector3(sx, sy, 1f);

            TextMesh tm = labelObj.AddComponent<TextMesh>();
            tm.text = text;
            tm.fontSize = 24;
            tm.characterSize = 1f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;

            MeshRenderer mr = labelObj.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.sortingOrder = 25;
            }
        }

        private static void BuildMultiStageUICanvas(
            FragmentUIManager uiMgr,
            GameObject repairShopRoot,
            GameObject stage1Root,
            GameObject stage2Root,
            GameObject stage3Root,
            GameObject past1Root,
            GameObject past2Root,
            GameObject past3Root,
            SpriteRenderer mainFloorSr)
        {
            Font defaultFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            GameObject esObj = new GameObject("EventSystem");
            Undo.RegisterCreatedObjectUndo(esObj, "Create EventSystem");
            esObj.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            System.Type inputSysModule = System.Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            if (inputSysModule != null)
            {
                esObj.AddComponent(inputSysModule);
            }
            else
            {
                esObj.AddComponent<StandaloneInputModule>();
            }
#else
            esObj.AddComponent<StandaloneInputModule>();
#endif

            GameObject canvasObj = new GameObject("FragmentUI_Canvas");
            Undo.RegisterCreatedObjectUndo(canvasObj, "Create FragmentUI_Canvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            canvasObj.AddComponent<GraphicRaycaster>();

            Sprite uiFrameSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteFolder}/Spr_UI_FrameDark.png");
            Sprite uiButtonSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteFolder}/Spr_UI_Button.png");
            Sprite titleBgSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteFolder}/Spr_UI_TitleBg.png");

            // 1. 상단 바 (엔틱 다크 우드 + 골드 하단 라인 + 통일감 있는 베벨 버튼)
            GameObject topBar = CreateUIPanel(canvasObj.transform, "TopBar", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -44f), Vector2.zero, new Color(0.10f, 0.08f, 0.09f, 0.96f));
            CreateUIPanel(topBar.transform, "TopBarGoldTrim", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(0f, 2f), new Color(0.76f, 0.60f, 0.34f, 0.95f));
            Text headerTitleText = CreateUIText(topBar.transform, "HeaderTitleText", "기억 수리점 공방", defaultFont, 13, TextAnchor.MiddleLeft, new Color(0.96f, 0.92f, 0.84f, 1f), new Vector2(0f, 0f), new Vector2(0.56f, 1f), new Vector2(16f, 2f), Vector2.zero);
            AddTextShadow(headerTitleText);

            CreateStyledButton(topBar.transform, "Btn_Shop", "수리점", defaultFont, 12, uiButtonSprite, new Vector2(0.575f, 0.16f), new Vector2(0.652f, 0.84f), new Color(0.42f, 0.30f, 0.20f, 1f), uiMgr.EnterRepairShop);
            CreateStyledButton(topBar.transform, "Btn_Ep1", "Ep.1", defaultFont, 12, uiButtonSprite, new Vector2(0.660f, 0.16f), new Vector2(0.735f, 0.84f), new Color(0.52f, 0.35f, 0.20f, 1f), uiMgr.EnterStage1);
            CreateStyledButton(topBar.transform, "Btn_Ep2", "Ep.2", defaultFont, 12, uiButtonSprite, new Vector2(0.743f, 0.16f), new Vector2(0.818f, 0.84f), new Color(0.24f, 0.36f, 0.48f, 1f), uiMgr.EnterStage2);
            CreateStyledButton(topBar.transform, "Btn_Ep3", "Ep.3", defaultFont, 12, uiButtonSprite, new Vector2(0.826f, 0.16f), new Vector2(0.901f, 0.84f), new Color(0.36f, 0.26f, 0.46f, 1f), uiMgr.EnterStage3);
            CreateStyledButton(topBar.transform, "Btn_Reset", "초기화", defaultFont, 12, uiButtonSprite, new Vector2(0.912f, 0.16f), new Vector2(0.988f, 0.84f), new Color(0.48f, 0.22f, 0.22f, 1f), uiMgr.ResetPuzzleMap);

            // 2. 좌측 상태/진행 카드 (컴팩트 RPG 골드 프레임 — 맵 시야 방해 최소화)
            GameObject leftPanel = CreateFramedPanel(canvasObj.transform, "InventoryPanel", uiFrameSprite, new Vector2(0.012f, 0.56f), new Vector2(0.195f, 0.915f), Vector2.zero, Vector2.zero);
            Text inventoryText = CreateUIText(leftPanel.transform, "InventoryStatusText", "진행 현황", defaultFont, 12, TextAnchor.UpperLeft, new Color(0.95f, 0.92f, 0.86f, 1f), Vector2.zero, Vector2.one, new Vector2(14f, 12f), new Vector2(-14f, -12f));
            inventoryText.lineSpacing = 1.15f;
            AddTextShadow(inventoryText);

            // 3. 하단 상호작용 안내바 (중앙 슬림 플로팅 프레임)
            GameObject promptBar = CreateFramedPanel(canvasObj.transform, "PromptBar", uiFrameSprite, new Vector2(0.30f, 0.018f), new Vector2(0.70f, 0.074f), Vector2.zero, Vector2.zero);
            Text promptText = CreateUIText(promptBar.transform, "PromptText", "상호작용 안내", defaultFont, 13, TextAnchor.MiddleCenter, new Color(0.98f, 0.88f, 0.54f, 1f), Vector2.zero, Vector2.one, new Vector2(14f, 0f), new Vector2(-14f, 0f));
            AddTextShadow(promptText);

            // 4. 하단 RPG 대화창 (중앙 정렬 골드 프레임 + 화자 구분선)
            GameObject dialogPanel = CreateFramedPanel(canvasObj.transform, "DialogPanel", uiFrameSprite, new Vector2(0.15f, 0.088f), new Vector2(0.85f, 0.242f), Vector2.zero, Vector2.zero);
            Text dialogSpeakerText = CreateUIText(dialogPanel.transform, "DialogSpeakerText", "기억 수리점", defaultFont, 15, TextAnchor.MiddleLeft, new Color(0.96f, 0.82f, 0.44f, 1f), new Vector2(0f, 0.66f), new Vector2(1f, 0.96f), new Vector2(20f, 0f), new Vector2(-20f, -2f));
            dialogSpeakerText.fontStyle = FontStyle.Bold;
            AddTextShadow(dialogSpeakerText);
            CreateUIPanel(dialogPanel.transform, "DialogDivider", new Vector2(0.025f, 0.64f), new Vector2(0.975f, 0.64f), Vector2.zero, new Vector2(0f, 1.5f), new Color(0.72f, 0.56f, 0.32f, 0.45f));
            Text dialogBodyText = CreateUIText(dialogPanel.transform, "DialogBodyText", "내용", defaultFont, 14, TextAnchor.UpperLeft, new Color(0.96f, 0.94f, 0.90f, 1f), new Vector2(0f, 0.06f), new Vector2(1f, 0.60f), new Vector2(20f, 2f), new Vector2(-20f, -2f));
            dialogBodyText.lineSpacing = 1.2f;
            AddTextShadow(dialogBodyText);
            dialogPanel.SetActive(false);

            // 중앙 퍼즐 모달 창 (동일한 골드 프레임 테마 적용)
            GameObject slotChoicePanel = CreateFramedPanel(canvasObj.transform, "SlotChoicePanel", uiFrameSprite, new Vector2(0.24f, 0.24f), new Vector2(0.94f, 0.89f), Vector2.zero, Vector2.zero);
            Text choiceTitle = CreateUIText(slotChoicePanel.transform, "ChoiceTitleText", "퍼즐 제목", defaultFont, 17, TextAnchor.MiddleCenter, new Color(0.98f, 0.86f, 0.46f, 1f), new Vector2(0f, 0.85f), new Vector2(1f, 0.97f), new Vector2(20f, 0f), new Vector2(-20f, 0f));
            choiceTitle.fontStyle = FontStyle.Bold;
            AddTextShadow(choiceTitle);
            Text choiceDesc = CreateUIText(slotChoicePanel.transform, "ChoiceDescText", "퍼즐 설명", defaultFont, 13, TextAnchor.MiddleCenter, new Color(0.92f, 0.90f, 0.86f, 1f), new Vector2(0f, 0.72f), new Vector2(1f, 0.85f), new Vector2(20f, 0f), new Vector2(-20f, 0f));
            Text choiceResult = CreateUIText(slotChoicePanel.transform, "ChoiceResultText", "퍼즐 상태", defaultFont, 14, TextAnchor.MiddleCenter, new Color(0.65f, 0.92f, 0.96f, 1f), new Vector2(0f, 0.59f), new Vector2(1f, 0.72f), new Vector2(20f, 0f), new Vector2(-20f, 0f));

            GameObject btnContainer = new GameObject("ChoiceButtonContainer");
            btnContainer.transform.SetParent(slotChoicePanel.transform, false);
            RectTransform containerRt = btnContainer.AddComponent<RectTransform>();
            containerRt.anchorMin = new Vector2(0.06f, 0.05f);
            containerRt.anchorMax = new Vector2(0.94f, 0.57f);
            containerRt.offsetMin = Vector2.zero;
            containerRt.offsetMax = Vector2.zero;
            VerticalLayoutGroup vlg = btnContainer.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 6f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            slotChoicePanel.SetActive(false);

            uiMgr.BindMultiStageReferences(
                headerTitleText,
                inventoryText,
                promptText,
                dialogPanel,
                dialogSpeakerText,
                dialogBodyText,
                slotChoicePanel,
                choiceTitle,
                choiceDesc,
                choiceResult,
                btnContainer.transform,
                repairShopRoot,
                stage1Root,
                stage2Root,
                stage3Root,
                past1Root,
                past2Root,
                past3Root,
                mainFloorSr
            );

            // =================================================================
            // 5. 시작 화면 UI (픽셀아트 공방 배경 + 엔틱 골드 타이틀 카드)
            // =================================================================
            GameObject titlePanel = CreateUIPanel(canvasObj.transform, "TitleScreenPanel", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.white);
            Image titleBgImg = titlePanel.GetComponent<Image>();
            if (titleBgSprite != null)
            {
                titleBgImg.sprite = titleBgSprite;
                titleBgImg.preserveAspect = false;
            }
            else
            {
                titleBgImg.color = new Color(0.08f, 0.06f, 0.08f, 1f);
            }

            GameObject titleCard = CreateFramedPanel(titlePanel.transform, "TitleCard", uiFrameSprite, new Vector2(0.28f, 0.52f), new Vector2(0.72f, 0.80f), Vector2.zero, Vector2.zero);
            Text logoTxt = CreateUIText(titleCard.transform, "TitleLogo", "FRAGMENT", defaultFont, 54, TextAnchor.MiddleCenter, new Color(0.98f, 0.86f, 0.52f, 1f), new Vector2(0.05f, 0.42f), new Vector2(0.95f, 0.90f), Vector2.zero, Vector2.zero);
            logoTxt.fontStyle = FontStyle.Bold;
            AddTextShadow(logoTxt, new Vector2(2f, -2f));

            CreateUIPanel(titleCard.transform, "TitleDivider", new Vector2(0.22f, 0.40f), new Vector2(0.78f, 0.40f), Vector2.zero, new Vector2(0f, 1.5f), new Color(0.84f, 0.68f, 0.38f, 0.75f));

            Text subTxt = CreateUIText(titleCard.transform, "TitleSub", "기억을 수리하는 공방", defaultFont, 18, TextAnchor.MiddleCenter, new Color(0.94f, 0.88f, 0.76f, 1f), new Vector2(0.05f, 0.12f), new Vector2(0.95f, 0.38f), Vector2.zero, Vector2.zero);
            AddTextShadow(subTxt);

            CreateStyledButton(titlePanel.transform, "Btn_StartNewGame", "새로 시작하기", defaultFont, 16, uiButtonSprite, new Vector2(0.38f, 0.36f), new Vector2(0.62f, 0.44f), new Color(0.20f, 0.44f, 0.34f, 1f), uiMgr.StartNewGameFromTitle);
            CreateStyledButton(titlePanel.transform, "Btn_ContinueGame", "이어하기", defaultFont, 16, uiButtonSprite, new Vector2(0.38f, 0.26f), new Vector2(0.62f, 0.34f), new Color(0.22f, 0.32f, 0.48f, 1f), uiMgr.ContinueGameFromTitle);
            CreateStyledButton(titlePanel.transform, "Btn_QuitGame", "게임 종료", defaultFont, 15, uiButtonSprite, new Vector2(0.38f, 0.16f), new Vector2(0.62f, 0.24f), new Color(0.42f, 0.22f, 0.22f, 1f), uiMgr.QuitGame);

            GameObject ctrlPill = CreateFramedPanel(titlePanel.transform, "TitleControlsBar", uiFrameSprite, new Vector2(0.26f, 0.06f), new Vector2(0.74f, 0.13f), Vector2.zero, Vector2.zero);
            Text ctrlTxt = CreateUIText(ctrlPill.transform, "TitleControls", "이동  WASD / 방향키     상호작용  E / Space / 클릭", defaultFont, 13, TextAnchor.MiddleCenter, new Color(0.88f, 0.82f, 0.72f, 1f), Vector2.zero, Vector2.one, new Vector2(12f, 0f), new Vector2(-12f, 0f));
            AddTextShadow(ctrlTxt);
            titlePanel.SetActive(true);

            // =================================================================
            // 최종 엔딩 크레딧 화면 (EndingCreditsPanel)
            // =================================================================
            GameObject endingPanel = CreateUIPanel(canvasObj.transform, "EndingCreditsPanel", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.white);
            Image endBgImg = endingPanel.GetComponent<Image>();
            if (titleBgSprite != null)
            {
                endBgImg.sprite = titleBgSprite;
                endBgImg.preserveAspect = false;
            }
            else
            {
                endBgImg.color = new Color(0.06f, 0.05f, 0.08f, 1f);
            }

            GameObject endCard = CreateFramedPanel(endingPanel.transform, "EndingCard", uiFrameSprite, new Vector2(0.18f, 0.26f), new Vector2(0.82f, 0.82f), Vector2.zero, Vector2.zero);
            Text endTitle = CreateUIText(endCard.transform, "EndingTitle", "FRAGMENT", defaultFont, 38, TextAnchor.MiddleCenter, new Color(0.98f, 0.86f, 0.52f, 1f), new Vector2(0.08f, 0.74f), new Vector2(0.92f, 0.94f), Vector2.zero, Vector2.zero);
            endTitle.fontStyle = FontStyle.Bold;
            AddTextShadow(endTitle, new Vector2(2f, -2f));

            Text endMsg = CreateUIText(endCard.transform, "EndingMessage",
                "노신부의 빛바래지 않는 멜로디\n중년 여성의 슬픔을 안고 나아가는 용기\n그리고 마침내 자신의 과거와 마주한 기억 수리공\n\n상처를 회복한 주인공은 진짜 기억 수리점의 주인이 되어\n오늘도 새로운 손님을 맞이합니다.",
                defaultFont, 16, TextAnchor.MiddleCenter, new Color(0.95f, 0.92f, 0.86f, 1f), new Vector2(0.08f, 0.10f), new Vector2(0.92f, 0.72f), Vector2.zero, Vector2.zero);
            endMsg.lineSpacing = 1.25f;
            AddTextShadow(endMsg);

            CreateStyledButton(endingPanel.transform, "Btn_EndingToShop", "수리점으로 돌아가기", defaultFont, 15, uiButtonSprite, new Vector2(0.28f, 0.12f), new Vector2(0.48f, 0.20f), new Color(0.20f, 0.44f, 0.34f, 1f), uiMgr.CloseEndingToShop);
            CreateStyledButton(endingPanel.transform, "Btn_EndingToTitle", "타이틀 화면으로", defaultFont, 15, uiButtonSprite, new Vector2(0.52f, 0.12f), new Vector2(0.72f, 0.20f), new Color(0.28f, 0.32f, 0.46f, 1f), uiMgr.ShowTitleScreen);
            endingPanel.SetActive(false);

            // =================================================================
            // 화면 페이드 전환 오버레이 (FadeOverlay)
            // =================================================================
            GameObject fadeObj = CreateUIPanel(canvasObj.transform, "FadeOverlay", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.03f, 0.04f, 0.08f, 0f));
            Image fadeImg = fadeObj.GetComponent<Image>();
            fadeImg.raycastTarget = false;
            fadeObj.SetActive(false);

            uiMgr.BindTitleEndingAndFade(titlePanel, endingPanel, fadeImg);
        }

        private static GameObject CreateFramedPanel(Transform parent, string name, Sprite frameSprite, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            GameObject panel = CreateUIPanel(parent, name, anchorMin, anchorMax, offsetMin, offsetMax, frameSprite != null ? Color.white : new Color(0.11f, 0.09f, 0.10f, 0.94f));
            Image img = panel.GetComponent<Image>();
            if (frameSprite != null)
            {
                img.sprite = frameSprite;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 0.5f;
            }
            return panel;
        }

        private static void CreateStyledButton(Transform parent, string name, string label, Font font, int fontSize, Sprite buttonSprite, Vector2 anchorMin, Vector2 anchorMax, Color bgColor, UnityEngine.Events.UnityAction action)
        {
            GameObject btnObj = CreateUIPanel(parent, name, anchorMin, anchorMax, Vector2.zero, Vector2.zero, bgColor);
            Image img = btnObj.GetComponent<Image>();
            if (buttonSprite != null)
            {
                img.sprite = buttonSprite;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 0.6f;
            }
            Button btn = btnObj.AddComponent<Button>();
            btn.targetGraphic = img;
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.12f, 1.08f, 1.0f, 1f);
            cb.pressedColor = new Color(0.84f, 0.80f, 0.76f, 1f);
            btn.colors = cb;
            UnityEditor.Events.UnityEventTools.AddPersistentListener(btn.onClick, action);
            Text txt = CreateUIText(btnObj.transform, "Text", label, font, fontSize, TextAnchor.MiddleCenter, new Color(0.98f, 0.96f, 0.92f, 1f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            txt.fontStyle = FontStyle.Bold;
            AddTextShadow(txt);
        }

        private static void AddTextShadow(Text txt, Vector2? effectDistance = null)
        {
            if (txt == null) return;
            Shadow sh = txt.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.75f);
            sh.effectDistance = effectDistance ?? new Vector2(1f, -1f);
        }

        private static void CreateTopNavButton(Transform parent, string name, string label, Font font, Vector2 anchorMin, Vector2 anchorMax, Color bgColor, UnityEngine.Events.UnityAction action)
        {
            CreateStyledButton(parent, name, label, font, 12, null, anchorMin, anchorMax, bgColor, action);
        }

        private static GameObject CreateUIPanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, Color color)
        {
            GameObject panel = new GameObject(name);
            panel.transform.SetParent(parent, false);
            RectTransform rt = panel.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;

            Image img = panel.AddComponent<Image>();
            img.color = color;
            return panel;
        }

        private static Text CreateUIText(Transform parent, string name, string content, Font font, int fontSize, TextAnchor anchor, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            GameObject txtObj = new GameObject(name);
            txtObj.transform.SetParent(parent, false);
            RectTransform rt = txtObj.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;

            Text txt = txtObj.AddComponent<Text>();
            txt.font = font;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.alignment = anchor;
            txt.color = color;
            txt.supportRichText = true;
            return txt;
        }

        // =====================================================================
        // 고속 Color32[] 기반 고해상도 스테이지별 배경 & 프롭 생성기
        // =====================================================================
        private static void FitSpriteToWorldSize(Transform target, Sprite sprite, float targetWidth, float targetHeight)
        {
            if (target == null || sprite == null) return;
            Vector2 size = sprite.bounds.size;
            if (size.x > 0.001f && size.y > 0.001f)
            {
                target.localScale = new Vector3(targetWidth / size.x, targetHeight / size.y, 1f);
            }
        }

        private static void EnsureRichArtSprites()
        {
            if (!Directory.Exists(SpriteFolder))
            {
                Directory.CreateDirectory(SpriteFolder);
            }

            // 이미 고퀄리티 32비트 픽셀아트 일러스트로 덮어쓴 PNG들을 보존하고, 지하철역만 없으면 생성
            if (!File.Exists($"{SpriteFolder}/Spr_Map2_SubwayStation.png"))
                GenerateSubwayStationMapSprite($"{SpriteFolder}/Spr_Map2_SubwayStation.png");

            GenerateFountainPropSprite($"{SpriteFolder}/Spr_Fountain_HQ.png");
            GenerateEaselPropSprite($"{SpriteFolder}/Spr_Easel_HQ.png");

            GenerateVoidSlotSprite($"{SpriteFolder}/Spr_VoidSlot.png");
            GeneratePuzzlePieceSprite($"{SpriteFolder}/Spr_PuzzlePiece.png");
            GenerateCharacterSprite($"{SpriteFolder}/Spr_Character.png");
            GenerateClocktowerSprite($"{SpriteFolder}/Spr_Clocktower.png");
            GenerateTreeSprite($"{SpriteFolder}/Spr_Tree.png");
            GenerateStreetLampSprite($"{SpriteFolder}/Spr_StreetLamp.png");
            GenerateSimpleSquare($"{SpriteFolder}/Spr_Square.png");

            AssetDatabase.Refresh();

            ConfigureSpriteImporter($"{SpriteFolder}/Spr_RepairShop_2DRPG.png", 32f, FilterMode.Point, 1024);
            ConfigureSpriteImporter($"{SpriteFolder}/Spr_Map1_LivingRoom_Art.png", 32f, FilterMode.Point, 1024);
            ConfigureSpriteImporter($"{SpriteFolder}/Spr_Map2_SubwayStation.png", 32f, FilterMode.Point, 1024);
            ConfigureSpriteImporter($"{SpriteFolder}/Spr_Map3_MemoryFusion_Art.png", 32f, FilterMode.Point, 1024);
            ConfigureSpriteImporter($"{SpriteFolder}/Spr_Fountain_HQ.png", 48f, FilterMode.Point);
            ConfigureSpriteImporter($"{SpriteFolder}/Spr_Easel_HQ.png", 48f, FilterMode.Point);
            ConfigureSpriteImporter($"{SpriteFolder}/Spr_VoidSlot.png", 48f, FilterMode.Bilinear);
            ConfigureSpriteImporter($"{SpriteFolder}/Spr_Restored_Left.png", 48f, FilterMode.Point);
            ConfigureSpriteImporter($"{SpriteFolder}/Spr_Restored_Center.png", 48f, FilterMode.Point);
            ConfigureSpriteImporter($"{SpriteFolder}/Spr_Restored_Right.png", 48f, FilterMode.Point);
            ConfigureSpriteImporter($"{SpriteFolder}/Spr_Board_MusicSheet.png", 40f, FilterMode.Point, 1024);
            ConfigureSpriteImporter($"{SpriteFolder}/Spr_Board_Letter.png", 40f, FilterMode.Point, 1024);
            ConfigureSpriteImporter($"{SpriteFolder}/Spr_Board_MemoryTablet.png", 40f, FilterMode.Point, 1024);
            ConfigureSpriteImporter($"{SpriteFolder}/Spr_NPC_OldPriest.png", 64f, FilterMode.Point);
            ConfigureSpriteImporter($"{SpriteFolder}/Spr_NPC_Woman.png", 64f, FilterMode.Point);
            ConfigureSpriteImporter($"{SpriteFolder}/Spr_NPC_InnerVoice.png", 64f, FilterMode.Point);
            ConfigureSpriteImporter($"{SpriteFolder}/Spr_Item_MusicSheet.png", 64f, FilterMode.Point);
            ConfigureSpriteImporter($"{SpriteFolder}/Spr_Item_TornLetter.png", 64f, FilterMode.Point);
            ConfigureSpriteImporter($"{SpriteFolder}/Spr_Item_RiftKey.png", 64f, FilterMode.Point);
            ConfigureSpriteImporter($"{SpriteFolder}/Spr_PuzzlePiece.png", 64f, FilterMode.Bilinear);
            ConfigureSpriteImporter($"{SpriteFolder}/Spr_Character.png", 64f, FilterMode.Point);
            ConfigureSpriteImporter($"{SpriteFolder}/Spr_Clocktower.png", 48f, FilterMode.Point);
            ConfigureSpriteImporter($"{SpriteFolder}/Spr_Tree.png", 48f, FilterMode.Point);
            ConfigureSpriteImporter($"{SpriteFolder}/Spr_StreetLamp.png", 48f, FilterMode.Point);
            ConfigureSpriteImporter($"{SpriteFolder}/Spr_Square.png", 64f, FilterMode.Bilinear);
            ConfigureSpriteImporter($"{SpriteFolder}/Spr_UI_FrameDark.png", 100f, FilterMode.Point, 1024, new Vector4(8f, 8f, 8f, 8f));
            ConfigureSpriteImporter($"{SpriteFolder}/Spr_UI_Button.png", 100f, FilterMode.Point, 1024, new Vector4(6f, 6f, 6f, 6f));
            ConfigureSpriteImporter($"{SpriteFolder}/Spr_UI_TitleBg.png", 100f, FilterMode.Point, 1024);
        }

        /// <summary>
        /// 거점: 넓어진 『기억 수리점 대공방』 고해상도 배경 (768 x 544 px, PPU 48 -> 16.0 x 11.33 월드 유닛)
        /// 헤링본 원목 마루, 스테인드글라스 창문 3개, 고서적 책장, 황금 자수 벨벳 카펫, 3개의 의뢰 작업대 테이블을 렌더링합니다.
        /// </summary>
        private static void GenerateGrandRepairShopCanvas(string path)
        {
            if (File.Exists(path)) return;

            int w = 768;
            int h = 544;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[w * h];

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int idx = y * w + x;

                    // 1. 외곽 원목 몰딩 벽 테두리 (22px)
                    if (x < 22 || x >= w - 22 || y < 22 || y >= h - 22)
                    {
                        bool pillar = (x % 64 < 6) || (y % 64 < 6);
                        pixels[idx] = pillar ? new Color32(42, 28, 18, 255) : new Color32(68, 45, 28, 255);
                        continue;
                    }

                    // 2. 상단 고풍스러운 공방 벽면 & 아치형 스테인드글라스 창문 + 책장 (y >= 425)
                    if (y >= 425)
                    {
                        // 3개의 아치형 스테인드글라스 창문 (x=165, 384, 603)
                        float w1 = Vector2.Distance(new Vector2(x, y), new Vector2(165f, 480f));
                        float w2 = Vector2.Distance(new Vector2(x, y), new Vector2(384f, 480f));
                        float w3 = Vector2.Distance(new Vector2(x, y), new Vector2(603f, 480f));
                        if (w1 < 34f || w2 < 38f || w3 < 34f)
                        {
                            bool lead = (x % 10 == 0) || (y % 10 == 0);
                            pixels[idx] = lead ? new Color32(45, 35, 25, 255) : new Color32(115, 185, 235, 255);
                            continue;
                        }

                        bool shelf = (y % 24 < 5);
                        if (shelf)
                        {
                            pixels[idx] = new Color32(88, 56, 32, 255);
                        }
                        else if (x >= 50 && x <= w - 50 && (x % 12 < 9))
                        {
                            int tone = (x / 12 + y / 24) % 5;
                            pixels[idx] = tone == 0 ? new Color32(168, 62, 62, 255) :
                                          tone == 1 ? new Color32(62, 122, 168, 255) :
                                          tone == 2 ? new Color32(72, 145, 95, 255) :
                                          tone == 3 ? new Color32(195, 162, 72, 255) :
                                                      new Color32(138, 82, 165, 255);
                        }
                        else
                        {
                            pixels[idx] = new Color32(52, 36, 26, 255);
                        }
                        continue;
                    }

                    // 3. 3개의 에피소드 의뢰 수리 작업대 테이블 (좌: Ep.1, 중: Ep.2, 우: Ep.3)
                    bool onTable1 = (x >= 185 && x <= 295 && y >= 280 && y <= 335);
                    bool onTable2 = (x >= 395 && x <= 505 && y >= 280 && y <= 335);
                    bool onTable3 = (x >= 600 && x <= 710 && y >= 280 && y <= 335);
                    if (onTable1 || onTable2 || onTable3)
                    {
                        bool edge = (y < 286 || y > 329 || x % 55 < 4);
                        pixels[idx] = edge ? new Color32(82, 50, 26, 255) : new Color32(138, 92, 52, 255);
                        continue;
                    }

                    // 4. 중앙 대형 벨벳 자수 카펫 러그 (x: 96 ~ 672, y: 88 ~ 370)
                    if (x >= 96 && x <= 672 && y >= 88 && y <= 370)
                    {
                        bool outerGold = (x < 104 || x > 664 || y < 96 || y > 362);
                        bool innerGold = (x >= 116 && x <= 652 && y >= 108 && y <= 350) &&
                                         (x < 120 || x > 648 || y < 112 || y > 346);
                        if (outerGold || innerGold)
                        {
                            pixels[idx] = new Color32(218, 182, 82, 255);
                        }
                        else
                        {
                            float centerDist = Vector2.Distance(new Vector2(x, y), new Vector2(384f, 229f));
                            if (Mathf.Abs(centerDist - 58f) < 3f || Mathf.Abs(centerDist - 32f) < 2.5f)
                            {
                                pixels[idx] = new Color32(205, 168, 78, 255); // 중앙 황금 태엽 문양
                            }
                            else
                            {
                                bool diamond = ((x + y) % 18 == 0) || ((x - y + 1024) % 18 == 0);
                                pixels[idx] = diamond ? new Color32(122, 48, 58, 255) : new Color32(96, 38, 46, 255);
                            }
                        }
                        continue;
                    }

                    // 5. 헤링본 원목 마룻바닥 + 따뜻한 램프 조명 그라데이션
                    bool plankJoint = (y % 18 == 0) || ((x + (y / 18) * 32) % 64 == 0);
                    int grain = ((x * 7 + y * 13) % 14);
                    Color32 wood = plankJoint
                        ? new Color32(54, 36, 24, 255)
                        : new Color32((byte)(86 + grain), (byte)(60 + grain), (byte)(40 + grain / 2), 255);
                    pixels[idx] = wood;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        /// <summary>
        /// 확장된 스테이지 1~3 배경 캔버스 (864 x 624 px, PPU 48 -> 18.0 x 13.0 월드 유닛)
        /// stageType 1: 시계공의 황혼 시계탑 대광장
        /// stageType 2: 화가의 달빛 아틀리에 대정원
        /// stageType 3: 수리공의 별빛 기억 대성소
        /// </summary>
        private static void GenerateExpandedStageCanvas(string path, int stageType)
        {
            if (File.Exists(path)) return;

            int w = 864;
            int h = 624;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[w * h];

            // 가운데 수로(강물/연못/해자) Y 구간: 중심(y=312) 기준 276 ~ 372
            int canalMinY = 276;
            int canalMaxY = 372;

            // 3개 다리 X 중심: 왼쪽(x=211), 중앙(x=432), 오른쪽(x=653)
            float bridgeX1 = 211f;
            float bridgeX2 = 432f;
            float bridgeX3 = 653f;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int idx = y * w + x;

                    // 1. 외곽 성벽/화실담장/성소결계 테두리 (20px)
                    if (x < 20 || x >= w - 20 || y < 20 || y >= h - 20)
                    {
                        bool mortar = (y % 14 == 0) || ((x + (y / 14) * 18) % 32 == 0);
                        if (stageType == 1)
                            pixels[idx] = mortar ? new Color32(38, 44, 62, 255) : new Color32(78, 88, 116, 255);
                        else if (stageType == 2)
                            pixels[idx] = mortar ? new Color32(48, 36, 68, 255) : new Color32(92, 72, 128, 255);
                        else
                            pixels[idx] = mortar ? new Color32(28, 48, 64, 255) : new Color32(62, 108, 132, 255);
                        continue;
                    }

                    // 2. 가운데 수로 (운하 / 은하수 연못 / 차원 해자)
                    if (y >= canalMinY && y <= canalMaxY)
                    {
                        if (y < canalMinY + 9 || y > canalMaxY - 9)
                        {
                            // 석조 난간 강둑
                            bool joint = (x % 24 == 0);
                            Color32 bankCol = stageType == 1
                                ? (joint ? new Color32(58, 66, 84, 255) : new Color32(112, 124, 148, 255))
                                : stageType == 2
                                    ? (joint ? new Color32(72, 58, 96, 255) : new Color32(138, 118, 172, 255))
                                    : (joint ? new Color32(48, 82, 98, 255) : new Color32(185, 158, 82, 255));
                            pixels[idx] = bankCol;
                        }
                        else
                        {
                            float wave = Mathf.Sin((x * 0.06f) + (y * 0.14f)) * 0.5f + 0.5f;
                            Color cA = stageType == 1 ? new Color(0.09f, 0.28f, 0.48f) :
                                       stageType == 2 ? new Color(0.18f, 0.14f, 0.42f) :
                                                        new Color(0.05f, 0.12f, 0.24f);
                            Color cB = stageType == 1 ? new Color(0.18f, 0.46f, 0.70f) :
                                       stageType == 2 ? new Color(0.36f, 0.26f, 0.68f) :
                                                        new Color(0.12f, 0.34f, 0.52f);
                            Color water = Color.Lerp(cA, cB, wave);
                            if ((x * 3 + y * 5) % 89 == 0 && wave > 0.68f)
                            {
                                water = stageType == 2 ? new Color(0.95f, 0.75f, 1.0f) : new Color(0.55f, 0.88f, 1.0f);
                            }
                            pixels[idx] = water;
                        }
                        continue;
                    }

                    // 3. 아래쪽 탐색 대광장/정원 (y < canalMinY)
                    if (y < canalMinY)
                    {
                        // 중앙 분수대 원형 로터리 광장 (중심 x=432, y=155, 반경 74)
                        float rotaryDist = Vector2.Distance(new Vector2(x, y), new Vector2(432f, 155f));
                        bool onRotary = rotaryDist <= 74f;
                        bool onPath1 = Mathf.Abs(x - bridgeX1) < 42f && y >= 72;
                        bool onPath2 = Mathf.Abs(x - bridgeX2) < 46f && y >= 48;
                        bool onPath3 = Mathf.Abs(x - bridgeX3) < 42f && y >= 72;
                        bool onMainAve = (y >= 125 && y <= 185 && x >= 110 && x <= 754);
                        bool onLowerAve = (y >= 56 && y <= 92 && x >= 165 && x <= 699);

                        if (onRotary || onPath1 || onPath2 || onPath3 || onMainAve || onLowerAve)
                        {
                            int bx = x + ((y / 16) % 2) * 12;
                            bool joint = (y % 16 == 0) || (bx % 24 == 0);
                            // 로터리 황금/대리석 원형 테두리
                            if (Mathf.Abs(rotaryDist - 72f) < 3.0f || Mathf.Abs(rotaryDist - 42f) < 2.2f)
                            {
                                pixels[idx] = new Color32(212, 182, 92, 255);
                            }
                            else if (stageType == 1)
                            {
                                pixels[idx] = joint ? new Color32(54, 60, 76, 255) : new Color32(96, 104, 124, 255);
                            }
                            else if (stageType == 2)
                            {
                                pixels[idx] = joint ? new Color32(64, 52, 86, 255) : new Color32(112, 94, 142, 255);
                            }
                            else
                            {
                                pixels[idx] = joint ? new Color32(36, 62, 78, 255) : new Color32(68, 104, 126, 255);
                            }
                        }
                        else
                        {
                            // 정원 잔디밭 & 화단 디테일
                            int noise = ((x * 19 + y * 31) % 20);
                            if (stageType == 1)
                            {
                                Color32 grass = new Color32((byte)(34 + noise / 2), (byte)(76 + noise), (byte)(58 + noise / 2), 255);
                                if ((x * 13 + y * 29) % 173 == 0) grass = new Color32(245, 215, 85, 255);
                                else if ((x * 23 + y * 17) % 211 == 0) grass = new Color32(245, 135, 195, 255);
                                pixels[idx] = grass;
                            }
                            else if (stageType == 2)
                            {
                                // 보랏빛 라벤더 달빛 정원 + 물감 꽃송이
                                Color32 garden = new Color32((byte)(46 + noise / 2), (byte)(42 + noise / 2), (byte)(82 + noise), 255);
                                if ((x * 17 + y * 23) % 157 == 0) garden = new Color32(125, 225, 255, 255);
                                else if ((x * 29 + y * 13) % 181 == 0) garden = new Color32(255, 145, 225, 255);
                                pixels[idx] = garden;
                            }
                            else
                            {
                                // 별빛 성소 기어 회로 바닥
                                bool circuit = ((x % 48 == 0 && y % 24 < 18) || (y % 48 == 0 && x % 24 < 18));
                                pixels[idx] = circuit
                                    ? new Color32(165, 142, 68, 255)
                                    : new Color32((byte)(22 + noise / 3), (byte)(36 + noise / 2), (byte)(56 + noise / 2), 255);
                            }
                        }
                        continue;
                    }

                    // 4. 위쪽 과거의 기억 대광장/테라스/신전 (y > canalMaxY)
                    if (y > canalMaxY)
                    {
                        float cx = 432f;
                        float cy = 492f;
                        float dist = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy));
                        bool inGrandPlaza = (x >= 76 && x <= w - 76 && y <= h - 34);

                        if (inGrandPlaza)
                        {
                            bool tileGrid = (x % 28 == 0) || (y % 28 == 0);
                            bool checker = ((x / 28 + y / 28) % 2 == 0);

                            // 대형 이중 마법진 / 시계 다이얼 / 팔레트 링
                            if (Mathf.Abs(dist - 88f) < 2.8f || Mathf.Abs(dist - 58f) < 2.4f)
                            {
                                pixels[idx] = new Color32(222, 188, 86, 255);
                            }
                            else if (stageType == 1)
                            {
                                pixels[idx] = tileGrid
                                    ? new Color32(58, 64, 86, 255)
                                    : (checker ? new Color32(84, 92, 118, 255) : new Color32(76, 84, 108, 255));
                            }
                            else if (stageType == 2)
                            {
                                pixels[idx] = tileGrid
                                    ? new Color32(68, 54, 96, 255)
                                    : (checker ? new Color32(106, 86, 142, 255) : new Color32(92, 74, 126, 255));
                            }
                            else
                            {
                                pixels[idx] = tileGrid
                                    ? new Color32(48, 78, 96, 255)
                                    : (checker ? new Color32(64, 102, 124, 255) : new Color32(54, 88, 108, 255));
                            }
                        }
                        else
                        {
                            int noise = ((x * 19 + y * 31) % 20);
                            pixels[idx] = stageType == 1
                                ? new Color32((byte)(34 + noise / 2), (byte)(76 + noise), (byte)(58 + noise / 2), 255)
                                : stageType == 2
                                    ? new Color32((byte)(46 + noise / 2), (byte)(42 + noise / 2), (byte)(82 + noise), 255)
                                    : new Color32((byte)(22 + noise / 3), (byte)(36 + noise / 2), (byte)(56 + noise / 2), 255);
                        }
                    }
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        /// <summary>
        /// 광장 중앙 원형 석조 분수대 프롭 (72 x 72 px)
        /// </summary>
        private static void GenerateFountainPropSprite(string path)
        {
            if (File.Exists(path)) return;
            int size = 72;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float c = 35.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c));
                    if (d > 32f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                    else if (d >= 26f)
                    {
                        tex.SetPixel(x, y, new Color(0.62f, 0.66f, 0.76f, 1f)); // 석조 분수 테두리
                    }
                    else if (d <= 8f)
                    {
                        tex.SetPixel(x, y, new Color(0.85f, 0.92f, 1.0f, 1f)); // 중앙 물줄기 코어
                    }
                    else
                    {
                        float ripple = Mathf.Sin(d * 0.8f) * 0.5f + 0.5f;
                        tex.SetPixel(x, y, Color.Lerp(new Color(0.18f, 0.55f, 0.82f, 1f), new Color(0.45f, 0.85f, 0.98f, 1f), ripple));
                    }
                }
            }

            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        /// <summary>
        /// 화가의 대형 원목 이젤 & 캔버스 프롭 (64 x 80 px)
        /// </summary>
        private static void GenerateEaselPropSprite(string path)
        {
            if (File.Exists(path)) return;
            int w = 64;
            int h = 80;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            float cx = 31.5f;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    // 캔버스 액자 (x: 12~52, y: 26~66)
                    if (x >= 12 && x <= 52 && y >= 26 && y <= 66)
                    {
                        bool frame = (x < 16 || x > 48 || y < 30 || y > 62);
                        if (frame)
                        {
                            tex.SetPixel(x, y, new Color(0.78f, 0.62f, 0.28f, 1f));
                        }
                        else
                        {
                            // 달빛 밤하늘 풍경화
                            float moon = Vector2.Distance(new Vector2(x, y), new Vector2(38f, 52f));
                            tex.SetPixel(x, y, moon < 6f ? new Color(1f, 0.95f, 0.65f, 1f) : new Color(0.24f, 0.32f, 0.62f, 1f));
                        }
                        continue;
                    }

                    // 이젤 나무 다리
                    bool leftLeg = Mathf.Abs((x - 18f) - (y - 6f) * 0.25f) < 2.2f && y >= 6 && y <= 74;
                    bool rightLeg = Mathf.Abs((x - 45f) + (y - 6f) * 0.25f) < 2.2f && y >= 6 && y <= 74;
                    bool centerLeg = Mathf.Abs(x - cx) < 2.0f && y >= 8 && y <= 76;
                    if (leftLeg || rightLeg || centerLeg)
                    {
                        tex.SetPixel(x, y, new Color(0.48f, 0.30f, 0.16f, 1f));
                    }
                    else
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                }
            }

            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        /// <summary>
        /// 거점 맵: 『기억 수리점 공방 (Memory Repair Shop)』 32비트 2D RPG 도트 맵 (480 x 320 px)
        /// 1~3번 챕터와 동일한 깔끔한 2D RPG 도트 화풍으로 원목 마루, 스테인드글라스 창문, 기억 유리병 책장, 황금 자수 카펫, 3개의 의뢰 작업대를 그립니다.
        /// </summary>
        private static void GenerateRepairShop2DRPGMapSprite(string path)
        {
            int w = 480;
            int h = 320;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[w * h];

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int idx = y * w + x;

                    // 1. 외곽 원목 몰딩 벽 테두리
                    if (x < 12 || x >= w - 12 || y < 12 || y >= h - 12)
                    {
                        pixels[idx] = new Color32(52, 36, 26, 255);
                        continue;
                    }

                    // 2. 상단 공방 벽면 (y >= 242): 아치형 스테인드글라스 창문 + 중앙 황금 벽시계 + 좌우 기억 유리병 책장
                    if (y >= 242)
                    {
                        // 중앙 황금 벽시계 (x=240, y=276, 반경 18)
                        float clockDist = Vector2.Distance(new Vector2(x, y), new Vector2(240f, 276f));
                        if (clockDist <= 18f)
                        {
                            if (clockDist >= 14.5f) pixels[idx] = new Color32(228, 190, 82, 255); // 황금 테두리
                            else if ((Mathf.Abs(x - 240) < 2 && y >= 276 && y <= 286) || (Mathf.Abs(y - 276) < 2 && x >= 232 && x <= 240))
                                pixels[idx] = new Color32(42, 36, 32, 255); // 시계 바늘
                            else pixels[idx] = new Color32(248, 240, 215, 255); // 시계판
                            continue;
                        }

                        // 좌/우 아치형 스테인드글라스 창문 (x=150, x=330, y=274)
                        float winL = Vector2.Distance(new Vector2(x, y), new Vector2(150f, 276f));
                        float winR = Vector2.Distance(new Vector2(x, y), new Vector2(330f, 276f));
                        if (winL <= 18f || winR <= 18f)
                        {
                            bool frame = (winL >= 15f && winL <= 18f) || (winR >= 15f && winR <= 18f) || (x % 9 == 0) || (y % 9 == 0);
                            pixels[idx] = frame ? new Color32(82, 58, 40, 255) : new Color32(128, 192, 238, 255);
                            continue;
                        }

                        // 좌측(x: 24~114) & 우측(x: 366~456) 기억 보관 유리병 & 책장
                        if ((x >= 24 && x <= 114 || x >= 366 && x <= 456) && y >= 248 && y <= 302)
                        {
                            if (x == 24 || x == 114 || x == 366 || x == 456 || y % 16 < 3)
                            {
                                pixels[idx] = new Color32(94, 62, 38, 255);
                            }
                            else if (x % 8 < 6)
                            {
                                int jar = (x / 8 + y / 16) % 4;
                                pixels[idx] = jar == 0 ? new Color32(245, 205, 85, 255) :
                                              jar == 1 ? new Color32(95, 215, 195, 255) :
                                              jar == 2 ? new Color32(195, 118, 235, 255) :
                                                         new Color32(235, 108, 118, 255);
                            }
                            else
                            {
                                pixels[idx] = new Color32(58, 42, 32, 255);
                            }
                            continue;
                        }

                        // 공방 상단 벽지 & 걸레받이 몰딩
                        if (y < 248) pixels[idx] = new Color32(106, 74, 48, 255);
                        else pixels[idx] = (x % 16 == 0) ? new Color32(118, 86, 62, 255) : new Color32(134, 98, 70, 255);
                        continue;
                    }

                    // 3. 3개의 의뢰 작업대 테이블 (좌: x=70~160, 중: x=195~285, 우: x=320~410 / y=166~202)
                    bool onBench1 = (x >= 70 && x <= 160 && y >= 166 && y <= 202);
                    bool onBench2 = (x >= 195 && x <= 285 && y >= 166 && y <= 202);
                    bool onBench3 = (x >= 320 && x <= 410 && y >= 166 && y <= 202);
                    if (onBench1 || onBench2 || onBench3)
                    {
                        bool edge = (y < 170 || y > 198 || x == 70 || x == 160 || x == 195 || x == 285 || x == 320 || x == 410);
                        pixels[idx] = edge ? new Color32(82, 52, 30, 255) : new Color32(158, 110, 68, 255);
                        continue;
                    }

                    // 4. 중앙 대형 황금 자수 벨벳 카펫 (x: 68~412, y: 58~218)
                    if (x >= 68 && x <= 412 && y >= 58 && y <= 218)
                    {
                        bool outerGold = (x < 74 || x > 406 || y < 64 || y > 212);
                        bool innerGold = (x >= 82 && x <= 398 && y >= 72 && y <= 204) &&
                                         (x < 85 || x > 395 || y < 75 || y > 201);
                        if (outerGold || innerGold)
                        {
                            pixels[idx] = new Color32(224, 186, 86, 255);
                        }
                        else
                        {
                            float cDist = Vector2.Distance(new Vector2(x, y), new Vector2(240f, 118f));
                            if (Mathf.Abs(cDist - 26f) < 2.2f || Mathf.Abs(cDist - 14f) < 1.8f)
                                pixels[idx] = new Color32(215, 178, 82, 255); // 중앙 황금 태엽 문양
                            else
                                pixels[idx] = ((x + y) % 10 == 0) ? new Color32(142, 54, 66, 255) : new Color32(118, 42, 54, 255);
                        }
                        continue;
                    }

                    // 5. 하단 중앙 출입구 매트 (x: 204~276, y: 14~38)
                    if (x >= 204 && x <= 276 && y <= 38)
                    {
                        bool matEdge = (x < 208 || x > 272 || y < 18 || y > 34);
                        pixels[idx] = matEdge ? new Color32(188, 152, 78, 255) : new Color32(128, 92, 58, 255);
                        continue;
                    }

                    // 6. 좌/우 코너 관엽식물 화분
                    float pot1 = Vector2.Distance(new Vector2(x, y), new Vector2(36f, 222f));
                    float pot2 = Vector2.Distance(new Vector2(x, y), new Vector2(444f, 222f));
                    float pot3 = Vector2.Distance(new Vector2(x, y), new Vector2(36f, 36f));
                    float pot4 = Vector2.Distance(new Vector2(x, y), new Vector2(444f, 36f));
                    if (pot1 < 13f || pot2 < 13f || pot3 < 13f || pot4 < 13f)
                    {
                        pixels[idx] = ((x + y) % 5 == 0) ? new Color32(48, 122, 72, 255) : new Color32(72, 162, 92, 255);
                        continue;
                    }

                    // 7. 따뜻한 공방 오크 원목 마룻바닥
                    bool plank = (y % 12 == 0) || ((x + (y / 12) * 24) % 48 == 0);
                    int grain = (x * 5 + y * 9) % 10;
                    pixels[idx] = plank
                        ? new Color32(98, 68, 44, 255)
                        : new Color32((byte)(148 + grain), (byte)(108 + grain), (byte)(72 + grain / 2), 255);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        /// <summary>
        /// 1번 맵: 『집 거실 (Living Room)』 32비트 2D RPG 도트 맵 (480 x 320 px)
        /// 따뜻한 원목 마루, 상단 베란다 창문과 커튼, TV 장식장, 책장, 중앙 L자 소파 & 러그 & 커피 테이블, 화분, 하단 현관문!
        /// </summary>
        private static void GenerateLivingRoomMapSprite(string path)
        {
            int w = 480;
            int h = 320;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[w * h];

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    pixels[y * w + x] = SampleLivingRoomPixel(x, y, w, h);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        private static Color32 SampleLivingRoomPixel(int x, int y, int w, int h)
        {
            // 외곽 집 벽면 테두리
            if (x < 12 || x >= w - 12 || y < 12 || y >= h - 12)
                return new Color32(62, 46, 38, 255);

            // 상단 거실 벽면 (y >= 242)
            if (y >= 242)
            {
                // 왼쪽 대형 창문 (x: 42~162, y: 256~302) - 노을빛 하늘과 커튼
                if (x >= 42 && x <= 162 && y >= 256 && y <= 302)
                {
                    if (x < 56 || x > 148) return (x % 4 < 2) ? new Color32(218, 175, 138, 255) : new Color32(195, 148, 112, 255); // 커튼
                    if (x < 58 || x > 146 || y < 260 || y > 298 || Mathf.Abs(x - 102) < 2) return new Color32(118, 86, 62, 255); // 창틀
                    float t = (y - 260f) / 38f;
                    return Color.Lerp(new Color(0.95f, 0.58f, 0.35f), new Color(0.28f, 0.35f, 0.62f), t); // 노을 창밖 풍경
                }

                // 중앙 TV 장식장 & TV (x: 192~288, y: 244~292)
                if (x >= 198 && x <= 282 && y >= 262 && y <= 296)
                {
                    bool bezel = (x < 203 || x > 277 || y < 267 || y > 291);
                    return bezel ? new Color32(32, 34, 42, 255) : new Color32(68, 92, 118, 255); // TV 화면
                }
                if (x >= 186 && x <= 294 && y >= 244 && y <= 261)
                {
                    return (y % 6 == 0) ? new Color32(92, 62, 40, 255) : new Color32(138, 96, 62, 255); // TV 콘솔장
                }

                // 오른쪽 원목 책장 (x: 330~442, y: 246~304)
                if (x >= 330 && x <= 442 && y >= 246 && y <= 304)
                {
                    if (x < 335 || x > 437 || y % 16 < 3) return new Color32(102, 68, 42, 255);
                    int b = (x / 7 + y / 16) % 4;
                    return b == 0 ? new Color32(185, 78, 72, 255) :
                           b == 1 ? new Color32(72, 132, 178, 255) :
                           b == 2 ? new Color32(85, 152, 98, 255) :
                                    new Color32(215, 178, 78, 255);
                }

                // 따뜻한 크림 베이지 벽지 + 하단 걸레받이 몰딩
                if (y < 248) return new Color32(128, 94, 66, 255);
                return (x % 16 == 0) ? new Color32(218, 202, 176, 255) : new Color32(232, 218, 194, 255);
            }

            // 하단 우측 현관 타일 & 현관문 (x: 365~462, y: 14~64)
            if (x >= 365 && x <= 462 && y <= 64)
            {
                bool tile = (x % 16 == 0) || (y % 16 == 0);
                return tile ? new Color32(82, 86, 94, 255) : new Color32(128, 134, 144, 255);
            }

            // 중앙 L자 패브릭 소파 (가로 등받이 x: 150~330, y: 170~208 / 세로 팔걸이 x: 150~184, y: 120~170)
            bool onSofaTop = (x >= 152 && x <= 328 && y >= 174 && y <= 212);
            bool onSofaLeft = (x >= 152 && x <= 186 && y >= 118 && y <= 174);
            if (onSofaTop || onSofaLeft)
            {
                bool cushionLine = (x % 44 == 0) || (y == 202) || (x == 158);
                return cushionLine ? new Color32(128, 92, 68, 255) : new Color32(198, 156, 118, 255);
            }

            // 중앙 원목 커피 테이블 (x: 208~304, y: 118~154)
            if (x >= 208 && x <= 304 && y >= 118 && y <= 154)
            {
                bool border = (x < 212 || x > 300 || y < 122 || y > 150);
                return border ? new Color32(96, 62, 36, 255) : new Color32(156, 108, 68, 255);
            }

            // 중앙 거실 따뜻한 패브릭 러그 카펫 (x: 132~348, y: 88~224)
            if (x >= 132 && x <= 348 && y >= 88 && y <= 224)
            {
                bool rugEdge = (x < 138 || x > 342 || y < 94 || y > 218);
                if (rugEdge) return new Color32(198, 152, 86, 255);
                bool weave = ((x + y) % 8 == 0);
                return weave ? new Color32(172, 112, 92, 255) : new Color32(156, 98, 82, 255);
            }

            // 좌측 하단 & 우측 상단 관엽식물 화분
            float p1 = Vector2.Distance(new Vector2(x, y), new Vector2(46f, 218f));
            float p2 = Vector2.Distance(new Vector2(x, y), new Vector2(436f, 218f));
            if (p1 < 14f || p2 < 14f)
            {
                return ((x + y) % 5 == 0) ? new Color32(46, 118, 68, 255) : new Color32(68, 158, 88, 255);
            }

            // 따뜻한 원목 마룻바닥
            bool plank = (y % 12 == 0) || ((x + (y / 12) * 24) % 48 == 0);
            int grain = (x * 5 + y * 9) % 10;
            return plank
                ? new Color32(118, 84, 54, 255)
                : new Color32((byte)(172 + grain), (byte)(132 + grain), (byte)(88 + grain / 2), 255);
        }

        /// <summary>
        /// 2번 맵: 『지하철역 (Subway Station)』 32비트 2D RPG 도트 맵 (480 x 320 px)
        /// 상단 선로(자갈·침목·레일)와 정차 전동차·스크린도어, 노란 점자블록 안전선, 승강장 타일, 역명판 기둥, 벤치, 하단 개찰구!
        /// </summary>
        private static void GenerateSubwayStationMapSprite(string path)
        {
            int w = 480;
            int h = 320;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[w * h];

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    pixels[y * w + x] = SampleSubwayPixel(x, y, w, h);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        private static Color32 SampleSubwayPixel(int x, int y, int w, int h)
        {
            // 외곽 콘크리트 벽
            if (x < 10 || x >= w - 10 || y < 10 || y >= h - 10)
                return new Color32(42, 48, 58, 255);

            // 상단 지하철 선로 & 정차한 전동차 구역 (y >= 238)
            if (y >= 238)
            {
                // 전동차 지붕 및 창문 실루엣 (x: 40~440, y: 266~306)
                if (x >= 40 && x <= 440 && y >= 268 && y <= 306)
                {
                    if (y >= 274 && y <= 284 && (x % 42 >= 8 && x % 42 <= 32))
                        return new Color32(165, 215, 245, 255); // 전동차 창문 불빛
                    if (y >= 268 && y <= 272)
                        return new Color32(42, 118, 205, 255); // 지하철 파란 띠
                    return (x % 84 < 2) ? new Color32(72, 78, 88, 255) : new Color32(182, 190, 202, 255);
                }

                // 선로 철도 레일 2줄 + 나무 침목 + 자갈
                if (y == 248 || y == 249 || y == 260 || y == 261)
                    return new Color32(168, 176, 188, 255); // 금속 레일
                if (x % 14 < 5 && y >= 244 && y <= 265)
                    return new Color32(78, 62, 52, 255); // 침목
                int gravel = (x * 17 + y * 29) % 24;
                return new Color32((byte)(44 + gravel), (byte)(46 + gravel), (byte)(54 + gravel), 255);
            }

            // 스크린도어 경계 라인 (y: 230~237)
            if (y >= 230 && y <= 237)
            {
                bool doorGlass = (x % 60 >= 10 && x % 60 <= 50);
                return doorGlass ? new Color32(118, 172, 205, 255) : new Color32(82, 92, 106, 255);
            }

            // 노란색 안전선 & 점자블록 (y: 212~224)
            if (y >= 212 && y <= 224)
            {
                bool dot = (x % 4 < 2) && (y % 4 < 2);
                return dot ? new Color32(248, 212, 52, 255) : new Color32(222, 178, 28, 255);
            }

            // 승강장 기둥 3개 (파란 역명판 띠 포함: x=100, 240, 380 / y=135~168)
            bool onPillar = (Mathf.Abs(x - 100) < 16 || Mathf.Abs(x - 240) < 16 || Mathf.Abs(x - 380) < 16) && (y >= 135 && y <= 168);
            if (onPillar)
            {
                if (y >= 148 && y <= 156) return new Color32(36, 112, 208, 255); // 파란 역명판 띠
                return new Color32(198, 204, 214, 255);
            }

            // 승강장 대기 벤치 2개 (x: 138~202, 278~342 / y: 144~160)
            bool onBench = ((x >= 138 && x <= 202) || (x >= 278 && x <= 342)) && (y >= 144 && y <= 160);
            if (onBench)
            {
                return (x % 16 < 2) ? new Color32(58, 66, 78, 255) : new Color32(72, 128, 178, 255);
            }

            // 하단 지하철 개찰구 게이트 (y: 24~56)
            if (y >= 24 && y <= 56 && x >= 70 && x <= 410)
            {
                if (x % 48 < 12)
                {
                    if (y >= 46 && y <= 52) return new Color32(58, 218, 112, 255); // 초록 통과등
                    return new Color32(158, 166, 178, 255); // 금속 개찰구 기둥
                }
            }

            // 지하철 승강장 밝은 회색 대리석 바닥 타일
            bool grid = (x % 20 == 0) || (y % 20 == 0);
            int shade = ((x / 20 + y / 20) % 2 == 0) ? 6 : 0;
            return grid
                ? new Color32(96, 104, 118, 255)
                : new Color32((byte)(136 + shade), (byte)(144 + shade), (byte)(158 + shade), 255);
        }

        /// <summary>
        /// 3번 맵: 『기억 속의 공간 (Memory Dreamscape)』 32비트 2D RPG 도트 맵 (480 x 320 px)
        /// 1번맵(집 거실)과 2번맵(지하철역)이 중앙의 황금빛 기억 경계를 중심으로 자연스럽게 어우러지는 초현실 융합 공간!
        /// </summary>
        private static void GenerateMemoryFusionMapSprite(string path)
        {
            int w = 480;
            int h = 320;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[w * h];

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    // 왼쪽은 집 거실, 오른쪽은 지하철역이 물결치는 기억 경계선으로 자연스럽게 융합
                    float waveBoundary = (w * 0.5f) + Mathf.Sin(y * 0.045f) * 32f + Mathf.Cos(y * 0.09f) * 12f;
                    float distFromBoundary = x - waveBoundary;

                    Color32 homeCol = SampleLivingRoomPixel(x, y, w, h);
                    Color32 subwayCol = SampleSubwayPixel(x, y, w, h);

                    if (Mathf.Abs(distFromBoundary) < 5f)
                    {
                        // 두 기억이 만나는 황금빛 별빛 균열 경계
                        pixels[y * w + x] = new Color32(248, 218, 112, 255);
                    }
                    else if (Mathf.Abs(distFromBoundary) < 26f)
                    {
                        // 자연스러운 그라데이션 블렌딩 + 몽환적인 보라/황금 기억 안개
                        float t = Mathf.Clamp01((distFromBoundary + 26f) / 52f);
                        Color blended = Color.Lerp(homeCol, subwayCol, t);
                        blended = Color.Lerp(blended, new Color(0.62f, 0.52f, 0.88f, 1f), 0.22f);
                        if ((x * 23 + y * 41) % 131 == 0) blended = new Color(1f, 0.92f, 0.55f, 1f);
                        pixels[y * w + x] = blended;
                    }
                    else if (distFromBoundary < 0f)
                    {
                        // 왼쪽: 따뜻한 노을/기억빛이 감도는 집 거실
                        Color c = Color.Lerp(homeCol, new Color(0.95f, 0.78f, 0.52f, 1f), 0.12f);
                        pixels[y * w + x] = c;
                    }
                    else
                    {
                        // 오른쪽: 몽환적인 푸른빛이 감도는 지하철역
                        Color c = Color.Lerp(subwayCol, new Color(0.38f, 0.52f, 0.88f, 1f), 0.16f);
                        pixels[y * w + x] = c;
                    }
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        private static void GenerateVoidSlotSprite(string path)
        {
            int w = 132;
            int h = 112;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool onBorder = (x < 4 || x >= w - 4 || y < 4 || y >= h - 4);
                    bool dashed = ((x + y) / 10) % 2 == 0;

                    if (onBorder)
                    {
                        tex.SetPixel(x, y, dashed ? new Color(1.0f, 0.85f, 0.42f, 0.98f) : new Color(0.42f, 0.24f, 0.68f, 0.92f));
                        continue;
                    }

                    // 빈 배경 구멍(복원 시 이 가림막이 사라지며 아래의 실제 거실/지하철역 배경이 나타남!)
                    float nx = (x - w * 0.5f) / (w * 0.5f);
                    float ny = (y - h * 0.5f) / (h * 0.5f);
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    Color voidCol = Color.Lerp(new Color(0.06f, 0.05f, 0.12f, 0.94f), new Color(0.14f, 0.10f, 0.24f, 0.92f), Mathf.Clamp01(r));
                    if ((x * 37 + y * 53) % 181 == 0)
                    {
                        voidCol = new Color(0.75f, 0.65f, 1.0f, 0.9f);
                    }
                    tex.SetPixel(x, y, voidCol);
                }
            }

            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        private static void GenerateRestoredSlotSprite(string path, int slotType)
        {
            if (File.Exists(path)) return;
            int w = 132;
            int h = 96;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    if (x == 0 || x == w - 1 || y == 0 || y == h - 1)
                    {
                        tex.SetPixel(x, y, new Color(0.95f, 0.85f, 0.45f, 0.85f));
                        continue;
                    }

                    bool onBridge = (x >= 24 && x <= w - 24);
                    bool onBridgeRail = (x >= 20 && x < 24) || (x > w - 24 && x <= w - 20);

                    if (onBridgeRail)
                    {
                        bool post = (y % 18 < 6);
                        tex.SetPixel(x, y, post ? new Color(0.78f, 0.72f, 0.58f, 1f) : new Color(0.52f, 0.48f, 0.42f, 1f));
                        continue;
                    }

                    if (onBridge)
                    {
                        if (slotType == 1)
                        {
                            bool plank = (y % 8 == 0);
                            Color wood = plank ? new Color(0.32f, 0.22f, 0.14f, 1f) : new Color(0.52f, 0.36f, 0.22f, 1f);
                            float lampGlow = Vector2.Distance(new Vector2(x, y), new Vector2(40f, 52f));
                            if (lampGlow < 28f)
                            {
                                wood = Color.Lerp(new Color(1.0f, 0.88f, 0.45f, 1f), wood, lampGlow / 28f);
                            }
                            tex.SetPixel(x, y, wood);
                        }
                        else if (slotType == 2)
                        {
                            bool marbleGrid = (y % 12 == 0) || (x % 16 == 0);
                            Color marble = marbleGrid ? new Color(0.35f, 0.42f, 0.48f, 1f) : new Color(0.52f, 0.60f, 0.66f, 1f);
                            if (x >= 48 && x <= w - 48)
                            {
                                marble = (x == 48 || x == w - 48)
                                    ? new Color(0.95f, 0.82f, 0.35f, 1f)
                                    : new Color(0.28f, 0.58f, 0.48f, 1f);
                            }
                            tex.SetPixel(x, y, marble);
                        }
                        else
                        {
                            bool stone = (y % 10 == 0) || ((x + (y / 10) * 8) % 16 == 0);
                            Color pathCol = stone ? new Color(0.34f, 0.28f, 0.38f, 1f) : new Color(0.50f, 0.42f, 0.54f, 1f);
                            if (x >= 78 && x <= 98 && y >= 36 && y <= 64)
                            {
                                pathCol = (y % 6 == 0) ? new Color(0.35f, 0.20f, 0.12f, 1f) : new Color(0.62f, 0.38f, 0.22f, 1f);
                            }
                            else if ((x * 17 + y * 29) % 43 == 0)
                            {
                                pathCol = new Color(1.0f, 0.68f, 0.86f, 1f);
                            }
                            tex.SetPixel(x, y, pathCol);
                        }
                    }
                    else
                    {
                        float wave = Mathf.Sin((x * 0.1f) + (y * 0.15f)) * 0.5f + 0.5f;
                        Color water = Color.Lerp(new Color(0.14f, 0.38f, 0.62f, 1f), new Color(0.24f, 0.56f, 0.80f, 1f), wave);
                        tex.SetPixel(x, y, water);
                    }
                }
            }

            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        private static void GeneratePuzzlePieceSprite(string path)
        {
            if (File.Exists(path)) return;
            int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float c = 31.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool inBody = (x >= 14 && x <= 49 && y >= 14 && y <= 49);
                    bool inTopKnob = Vector2.Distance(new Vector2(x, y), new Vector2(c, 52f)) <= 7.5f;
                    bool inRightKnob = Vector2.Distance(new Vector2(x, y), new Vector2(52f, c)) <= 7.5f;
                    bool inBottomHole = Vector2.Distance(new Vector2(x, y), new Vector2(c, 15f)) <= 6.2f;

                    bool inside = (inBody || inTopKnob || inRightKnob) && !inBottomHole;
                    if (!inside)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    bool border = (x <= 16 || x >= 47 || y <= 16 || y >= 47);
                    tex.SetPixel(x, y, border ? Color.white : new Color(0.92f, 0.92f, 0.92f, 1f));
                }
            }

            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        private static void GenerateCharacterSprite(string path)
        {
            if (File.Exists(path)) return;
            int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float cx = 31.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float headDist = Vector2.Distance(new Vector2(x, y), new Vector2(cx, 41f));
                    float bodyDist = Vector2.Distance(new Vector2((x - cx) * 0.85f, (y - 21f) * 1.1f), Vector2.zero);
                    float shadowDist = Vector2.Distance(new Vector2((x - cx) * 0.7f, (y - 9f) * 2.2f), Vector2.zero);

                    if (headDist <= 12.5f)
                    {
                        if (headDist >= 10.8f)
                        {
                            tex.SetPixel(x, y, new Color(0.15f, 0.18f, 0.25f, 1f));
                        }
                        else if (y >= 43)
                        {
                            tex.SetPixel(x, y, new Color(0.75f, 0.82f, 0.95f, 1f));
                        }
                        else if ((Mathf.Abs(x - 27f) <= 1.6f || Mathf.Abs(x - 36f) <= 1.6f) && Mathf.Abs(y - 38f) <= 2.2f)
                        {
                            tex.SetPixel(x, y, new Color(0.12f, 0.15f, 0.22f, 1f));
                        }
                        else
                        {
                            tex.SetPixel(x, y, new Color(1.0f, 0.94f, 0.88f, 1f));
                        }
                    }
                    else if (bodyDist <= 13.5f && y <= 34)
                    {
                        if (bodyDist >= 11.8f)
                        {
                            tex.SetPixel(x, y, new Color(0.15f, 0.18f, 0.25f, 1f));
                        }
                        else if (Mathf.Abs(x - cx) <= 2.5f)
                        {
                            tex.SetPixel(x, y, new Color(1.0f, 0.90f, 0.55f, 1f));
                        }
                        else
                        {
                            tex.SetPixel(x, y, new Color(0.88f, 0.92f, 0.98f, 1f));
                        }
                    }
                    else
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                }
            }

            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        private static void GenerateClocktowerSprite(string path)
        {
            if (File.Exists(path)) return;
            int w = 96;
            int h = 112;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            float cx = 47.5f;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    if (y >= 78 && y <= 108)
                    {
                        float halfWidth = (108 - y) * 1.15f;
                        if (Mathf.Abs(x - cx) <= halfWidth)
                        {
                            tex.SetPixel(x, y, new Color(0.22f, 0.32f, 0.52f, 1f));
                            continue;
                        }
                    }

                    if (x >= 20 && x <= 76 && y >= 8 && y <= 78)
                    {
                        float clockDist = Vector2.Distance(new Vector2(x, y), new Vector2(cx, 54f));
                        if (clockDist <= 18f)
                        {
                            if (clockDist >= 15f)
                            {
                                tex.SetPixel(x, y, new Color(0.92f, 0.76f, 0.30f, 1f));
                            }
                            else
                            {
                                bool hand = (Mathf.Abs(x - cx) <= 1.5f && y >= 54 && y <= 66) ||
                                            (Mathf.Abs((x - cx) + (y - 54) * 0.7f) <= 1.5f && y >= 54 && y <= 63);
                                tex.SetPixel(x, y, hand ? new Color(0.15f, 0.15f, 0.20f, 1f) : new Color(0.98f, 0.95f, 0.85f, 1f));
                            }
                            continue;
                        }

                        if (Mathf.Abs(x - cx) <= 10f && y <= 26)
                        {
                            tex.SetPixel(x, y, new Color(0.25f, 0.18f, 0.12f, 1f));
                            continue;
                        }

                        bool brick = (y % 8 == 0) || ((x + (y / 8) * 10) % 18 == 0);
                        tex.SetPixel(x, y, brick ? new Color(0.32f, 0.35f, 0.44f, 1f) : new Color(0.46f, 0.50f, 0.60f, 1f));
                    }
                    else
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                }
            }

            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        private static void GenerateTreeSprite(string path)
        {
            if (File.Exists(path)) return;
            int w = 64;
            int h = 72;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            float cx = 31.5f;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float c1 = Vector2.Distance(new Vector2(x, y), new Vector2(cx, 46f));
                    float c2 = Vector2.Distance(new Vector2(x, y), new Vector2(cx - 11f, 38f));
                    float c3 = Vector2.Distance(new Vector2(x, y), new Vector2(cx + 11f, 38f));

                    if (c1 <= 17f || c2 <= 14f || c3 <= 14f)
                    {
                        float shade = (y - 24f) / 40f;
                        Color leaf = Color.Lerp(new Color(0.18f, 0.42f, 0.32f, 1f), new Color(0.32f, 0.68f, 0.48f, 1f), Mathf.Clamp01(shade));
                        if ((x * 13 + y * 29) % 53 == 0)
                        {
                            leaf = new Color(0.98f, 0.72f, 0.88f, 1f);
                        }
                        tex.SetPixel(x, y, leaf);
                    }
                    else if (Mathf.Abs(x - cx) <= 4.5f && y >= 8 && y <= 32)
                    {
                        tex.SetPixel(x, y, new Color(0.42f, 0.26f, 0.16f, 1f));
                    }
                    else
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                }
            }

            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        private static void GenerateStreetLampSprite(string path)
        {
            if (File.Exists(path)) return;
            int w = 48;
            int h = 64;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            float cx = 23.5f;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float lanternDist = Vector2.Distance(new Vector2(x, y), new Vector2(cx, 48f));
                    if (lanternDist <= 6.5f)
                    {
                        tex.SetPixel(x, y, new Color(1.0f, 0.92f, 0.55f, 1f));
                    }
                    else if (Mathf.Abs(x - cx) <= 2.0f && y >= 6 && y <= 46)
                    {
                        tex.SetPixel(x, y, new Color(0.25f, 0.28f, 0.35f, 1f));
                    }
                    else if (lanternDist <= 18f)
                    {
                        float alpha = (1f - lanternDist / 18f) * 0.38f;
                        tex.SetPixel(x, y, new Color(1.0f, 0.85f, 0.35f, alpha));
                    }
                    else
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                }
            }

            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        private static void GenerateSimpleSquare(string path)
        {
            if (File.Exists(path)) return;
            int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    tex.SetPixel(x, y, Color.white);
                }
            }
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        private static void ConfigureSpriteImporter(string path, float ppu, FilterMode filterMode, int maxTexSize = 1024, Vector4? border = null)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                bool changed = false;
                if (importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    changed = true;
                }
                if (importer.spriteImportMode != SpriteImportMode.Single)
                {
                    importer.spriteImportMode = SpriteImportMode.Single;
                    changed = true;
                }
                if (Mathf.Abs(importer.spritePixelsPerUnit - ppu) > 0.01f)
                {
                    importer.spritePixelsPerUnit = ppu;
                    changed = true;
                }
                if (importer.filterMode != filterMode)
                {
                    importer.filterMode = filterMode;
                    changed = true;
                }
                if (importer.maxTextureSize < maxTexSize)
                {
                    importer.maxTextureSize = maxTexSize;
                    changed = true;
                }
                if (importer.textureCompression != TextureImporterCompression.Uncompressed)
                {
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    changed = true;
                }
                if (border.HasValue && importer.spriteBorder != border.Value)
                {
                    importer.spriteBorder = border.Value;
                    changed = true;
                }
                if (changed)
                {
                    importer.SaveAndReimport();
                }
            }
        }
    }
}
#endif
