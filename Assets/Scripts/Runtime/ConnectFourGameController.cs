using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using ConnectFour.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
#endif

namespace ConnectFour.Runtime
{
    /// <summary>
    /// Minimalist Connect Four 7x6 game controller with supersampled crisp typography,
    /// physics drop animations, procedural sound effects, and asynchronous Minimax AI.
    /// </summary>
    public sealed class ConnectFourGameController : MonoBehaviour
    {
        // Palette — warm Scandinavian minimalist aesthetic
        private static readonly Color BgColor = Hex("#F3F1EC");
        private static readonly Color CardColor = Hex("#FFFFFF");
        private static readonly Color CardBorderColor = Hex("#E2DDD3");
        private static readonly Color BoardColor = Hex("#1E2430");
        private static readonly Color SlotCutoutColor = Hex("#E6E2D8");
        private static readonly Color HoverStripColor = new Color(1f, 1f, 1f, 0.07f);
        private static readonly Color HumanColor = Hex("#E65346");
        private static readonly Color AIColor = Hex("#F0B429");
        private static readonly Color TextPrimary = Hex("#1E2430");
        private static readonly Color TextMuted = Hex("#6F7684");
        private static readonly Color ActivePillBg = Hex("#1E2430");
        private static readonly Color ActivePillText = Hex("#FFFFFF");
        private static readonly Color InactivePillBg = Hex("#F0EDE6");
        private static readonly Color AccentGreen = Hex("#2F9E66");

        private const int FontSupersample = 3;
        private const float CellStep = 94f;
        private const float DiscSize = 76f;
        private const float BoardWidth = 716f;
        private const float BoardHeight = 622f;
        private const float BoardCenterY = -2f;
        private const float PreviewY = 354f;

        private readonly MinimaxAI _ai = new MinimaxAI();
        private GameState _state;
        private Player _startingPlayer = Player.Human;
        private int _searchDepth = 4;
        private int _humanScore;
        private int _aiScore;

        private bool _isInputLocked;
        private bool _isGameOver;
        private bool _showAnalysis;
        private int _hoveredColumn = -1;
        private int _sessionId;

        private SoundFX _sfx;
        private Font _uiFont;

        // Sprites
        private Sprite _roundedSprite;
        private Sprite _shadowSprite;
        private Sprite _circleSprite;
        private Sprite _discSprite;
        private Sprite _ringSprite;

        // UI references
        private RectTransform _rootCanvasRect;
        private RectTransform _boardRect;
        private RectTransform _discsLayer;
        private RectTransform _winRingsLayer;
        private Image _hoverDiscImage;
        private RectTransform _hoverDiscRect;
        private float _hoverPreviewX;
        private bool _hoverPreviewVisible;

        private readonly Image[] _columnHighlightStrips = new Image[GameState.Columns];
        private readonly Text[] _columnScoreTexts = new Text[GameState.Columns];
        private readonly Dictionary<(int col, int row), Image> _placedDiscs = new Dictionary<(int, int), Image>();
        private readonly List<Image> _activeWinRings = new List<Image>();

        private RectTransform _lastMoveDot;
        private Image _lastMoveDotImage;

        private Image _statusDot;
        private Text _statusText;
        private Text _scoreText;
        private Text _analysisSummaryText;
        private GameObject _analysisSummaryObject;

        private readonly Button[] _depthButtons = new Button[3];
        private readonly Image[] _depthButtonBgs = new Image[3];
        private readonly Text[] _depthButtonLabels = new Text[3];

        private Image _starterBtnBg;
        private Text _starterBtnText;
        private Image _analysisBtnBg;
        private Text _analysisBtnText;
        private Image _soundBtnBg;
        private Text _soundBtnText;

        private Coroutine _pulseCoroutine;
        private Coroutine _turnCoroutine;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void BootstrapOnLoad()
        {
            if (FindAnyObjectByType<ConnectFourGameController>() == null)
            {
                var go = new GameObject("ConnectFourGame");
                go.AddComponent<ConnectFourGameController>();
            }
        }

        private void Awake()
        {
            Application.targetFrameRate = 120;
            LoadAssets();
            EnsureCamera();
            EnsureEventSystem();
            EnsureSoundFX();
            BuildUI();
            StartNewGame(animateClear: false);
        }

        private void Update()
        {
            UpdateHoverPreview();
            HandleKeyboardShortcuts();
        }

        private void LoadAssets()
        {
            _uiFont = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Inter", "Helvetica Neue", "Arial" }, 64);
            if (_uiFont == null)
            {
                _uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }

            _roundedSprite = ProceduralSprites.CreateRoundedRectSprite(128, 128, 28);
            _shadowSprite = ProceduralSprites.CreateSoftShadowSprite(160, 160, 32, 32);
            _circleSprite = ProceduralSprites.CreateCircleSprite(256);
            _discSprite = ProceduralSprites.CreateDiscSprite(256);
            _ringSprite = ProceduralSprites.CreateRingSprite(256, 0.11f);
        }

        private void EnsureCamera()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera");
                cam = camGo.AddComponent<Camera>();
                camGo.tag = "MainCamera";
                camGo.AddComponent<AudioListener>();
            }

            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = BgColor;
            cam.orthographic = true;
        }

        private void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null)
            {
                return;
            }

            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            esGo.AddComponent<InputSystemUIInputModule>();
#else
            esGo.AddComponent<StandaloneInputModule>();
#endif
        }

        private void EnsureSoundFX()
        {
            _sfx = gameObject.GetComponent<SoundFX>();
            if (_sfx == null)
            {
                _sfx = gameObject.AddComponent<SoundFX>();
            }
        }

        private void BuildUI()
        {
            var canvasGo = new GameObject("ConnectFourCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = false;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();
            _rootCanvasRect = canvasGo.GetComponent<RectTransform>();

            BuildHeaderBar(_rootCanvasRect);

            // Hover Preview Disc (above board)
            var previewGo = CreateUIObject("HoverPreviewDisc", _rootCanvasRect);
            _hoverDiscRect = previewGo.GetComponent<RectTransform>();
            _hoverDiscRect.sizeDelta = new Vector2(DiscSize * 0.86f, DiscSize * 0.86f);
            _hoverDiscRect.anchoredPosition = new Vector2(0f, PreviewY);
            _hoverDiscImage = previewGo.AddComponent<Image>();
            _hoverDiscImage.sprite = _discSprite;
            _hoverDiscImage.color = new Color(HumanColor.r, HumanColor.g, HumanColor.b, 0f);
            _hoverDiscImage.raycastTarget = false;

            // Board Shadow & Frame
            var boardShadowGo = CreateUIObject("BoardShadow", _rootCanvasRect);
            var shadowRect = boardShadowGo.GetComponent<RectTransform>();
            shadowRect.sizeDelta = new Vector2(BoardWidth + 56f, BoardHeight + 56f);
            shadowRect.anchoredPosition = new Vector2(0f, BoardCenterY - 12f);
            var shadowImg = boardShadowGo.AddComponent<Image>();
            shadowImg.sprite = _shadowSprite;
            shadowImg.type = Image.Type.Sliced;
            shadowImg.color = new Color(0.08f, 0.10f, 0.14f, 0.16f);
            shadowImg.raycastTarget = false;

            var boardGo = CreateUIObject("BoardFrame", _rootCanvasRect);
            _boardRect = boardGo.GetComponent<RectTransform>();
            _boardRect.sizeDelta = new Vector2(BoardWidth, BoardHeight);
            _boardRect.anchoredPosition = new Vector2(0f, BoardCenterY);
            var boardImg = boardGo.AddComponent<Image>();
            boardImg.sprite = _roundedSprite;
            boardImg.type = Image.Type.Sliced;
            boardImg.color = BoardColor;
            boardImg.raycastTarget = false;

            // Column hover highlight strips
            for (int col = 0; col < GameState.Columns; col++)
            {
                var stripGo = CreateUIObject($"ColHighlight_{col}", _boardRect);
                var stripRect = stripGo.GetComponent<RectTransform>();
                stripRect.sizeDelta = new Vector2(DiscSize + 12f, (GameState.Rows - 1) * CellStep + DiscSize + 16f);
                stripRect.anchoredPosition = new Vector2(GetColumnX(col), 0f);
                var stripImg = stripGo.AddComponent<Image>();
                stripImg.sprite = _roundedSprite;
                stripImg.type = Image.Type.Sliced;
                stripImg.color = new Color(1f, 1f, 1f, 0f);
                stripImg.raycastTarget = false;
                _columnHighlightStrips[col] = stripImg;
            }

            // Empty slot cutouts
            for (int row = 0; row < GameState.Rows; row++)
            {
                for (int col = 0; col < GameState.Columns; col++)
                {
                    var slotGo = CreateUIObject($"Slot_{col}_{row}", _boardRect);
                    var slotRect = slotGo.GetComponent<RectTransform>();
                    slotRect.sizeDelta = new Vector2(DiscSize, DiscSize);
                    slotRect.anchoredPosition = GetCellPosition(col, row);
                    var slotImg = slotGo.AddComponent<Image>();
                    slotImg.sprite = _circleSprite;
                    slotImg.color = SlotCutoutColor;
                    slotImg.raycastTarget = false;
                }
            }

            // Discs Layer
            var discsGo = CreateUIObject("DiscsLayer", _boardRect);
            _discsLayer = discsGo.GetComponent<RectTransform>();
            _discsLayer.sizeDelta = _boardRect.sizeDelta;
            _discsLayer.anchoredPosition = Vector2.zero;

            // Last Move Indicator Dot
            var dotGo = CreateUIObject("LastMoveDot", _boardRect);
            _lastMoveDot = dotGo.GetComponent<RectTransform>();
            _lastMoveDot.sizeDelta = new Vector2(14f, 14f);
            _lastMoveDotImage = dotGo.AddComponent<Image>();
            _lastMoveDotImage.sprite = _circleSprite;
            _lastMoveDotImage.color = new Color(1f, 1f, 1f, 0f);
            _lastMoveDotImage.raycastTarget = false;

            // Winning Rings Layer
            var winGo = CreateUIObject("WinRingsLayer", _boardRect);
            _winRingsLayer = winGo.GetComponent<RectTransform>();
            _winRingsLayer.sizeDelta = _boardRect.sizeDelta;
            _winRingsLayer.anchoredPosition = Vector2.zero;

            // Clickable Column Hitboxes
            for (int col = 0; col < GameState.Columns; col++)
            {
                var hitGo = CreateUIObject($"ColumnHitZone_{col}", _boardRect);
                var hitRect = hitGo.GetComponent<RectTransform>();
                hitRect.sizeDelta = new Vector2(CellStep, BoardHeight + 110f);
                hitRect.anchoredPosition = new Vector2(GetColumnX(col), 40f);
                var hitImg = hitGo.AddComponent<Image>();
                hitImg.color = new Color(0f, 0f, 0f, 0f);
                hitImg.raycastTarget = true;

                var zone = hitGo.AddComponent<ColumnClickZone>();
                zone.Initialize(col);
                zone.Hovered += OnColumnHovered;
                zone.Unhovered += OnColumnUnhovered;
                zone.Clicked += OnColumnClicked;
            }

            BuildAnalysisRow(_rootCanvasRect);
            BuildControlBar(_rootCanvasRect);
        }

        private void BuildHeaderBar(RectTransform parent)
        {
            var headerGo = CreateUIObject("HeaderBar", parent);
            var headerRect = headerGo.GetComponent<RectTransform>();
            headerRect.sizeDelta = new Vector2(776f, 64f);
            headerRect.anchoredPosition = new Vector2(0f, 438f);

            // Title (Left) — clean single line without extra subtitle
            CreateOversampledText(
                "Title",
                headerRect,
                "ЧЕТЫРЕ В РЯД",
                26,
                FontStyle.Bold,
                TextPrimary,
                TextAnchor.MiddleLeft,
                new Vector2(260f, 40f),
                new Vector2(-248f, 0f));

            // Status Pill (Center)
            var statusCard = CreateCard("StatusPill", headerRect, new Vector2(226f, 46f), new Vector2(12f, 0f), CardColor, CardBorderColor);
            var dotGo = CreateUIObject("StatusDot", statusCard);
            var dotRect = dotGo.GetComponent<RectTransform>();
            dotRect.sizeDelta = new Vector2(12f, 12f);
            dotRect.anchoredPosition = new Vector2(-78f, 0f);
            _statusDot = dotGo.AddComponent<Image>();
            _statusDot.sprite = _circleSprite;
            _statusDot.color = HumanColor;
            _statusDot.raycastTarget = false;

            _statusText = CreateOversampledText(
                "StatusLabel",
                statusCard,
                "Ваш ход",
                17,
                FontStyle.Bold,
                TextPrimary,
                TextAnchor.MiddleCenter,
                new Vector2(170f, 34f),
                new Vector2(10f, 0f));

            // Score Pill (Right) — minimal numeric score framed by player color dots
            var scoreCard = CreateCard("ScorePill", headerRect, new Vector2(146f, 46f), new Vector2(315f, 0f), CardColor, CardBorderColor);

            var humanDot = CreateUIObject("HumanScoreDot", scoreCard).AddComponent<Image>();
            humanDot.sprite = _circleSprite;
            humanDot.color = HumanColor;
            humanDot.raycastTarget = false;
            humanDot.rectTransform.sizeDelta = new Vector2(12f, 12f);
            humanDot.rectTransform.anchoredPosition = new Vector2(-46f, 0f);

            var aiDot = CreateUIObject("AIScoreDot", scoreCard).AddComponent<Image>();
            aiDot.sprite = _circleSprite;
            aiDot.color = AIColor;
            aiDot.raycastTarget = false;
            aiDot.rectTransform.sizeDelta = new Vector2(12f, 12f);
            aiDot.rectTransform.anchoredPosition = new Vector2(46f, 0f);

            _scoreText = CreateOversampledText(
                "ScoreText",
                scoreCard,
                "0 : 0",
                18,
                FontStyle.Bold,
                TextPrimary,
                TextAnchor.MiddleCenter,
                new Vector2(84f, 34f),
                Vector2.zero);
        }

        private void BuildAnalysisRow(RectTransform parent)
        {
            for (int col = 0; col < GameState.Columns; col++)
            {
                float x = GetColumnX(col);
                var scoreText = CreateOversampledText(
                    $"ColScore_{col}",
                    parent,
                    string.Empty,
                    14,
                    FontStyle.Bold,
                    TextMuted,
                    TextAnchor.MiddleCenter,
                    new Vector2(84f, 24f),
                    new Vector2(x, -338f));
                scoreText.gameObject.SetActive(false);
                _columnScoreTexts[col] = scoreText;
            }

            var summaryCard = CreateCard("AnalysisSummaryPill", parent, new Vector2(360f, 30f), new Vector2(0f, -372f), CardColor, CardBorderColor);
            _analysisSummaryObject = summaryCard.transform.parent.gameObject;
            _analysisSummaryText = CreateOversampledText(
                "SummaryText",
                summaryCard,
                "—",
                13,
                FontStyle.Normal,
                TextMuted,
                TextAnchor.MiddleCenter,
                new Vector2(340f, 26f),
                Vector2.zero);
            _analysisSummaryObject.SetActive(false);
        }

        private void BuildControlBar(RectTransform parent)
        {
            var barCard = CreateCard("ControlBar", parent, new Vector2(776f, 62f), new Vector2(0f, -444f), CardColor, CardBorderColor);

            // Depth segmented group
            CreateOversampledText(
                "DepthTitle",
                barCard,
                "Глубина",
                14,
                FontStyle.Bold,
                TextMuted,
                TextAnchor.MiddleLeft,
                new Vector2(72f, 30f),
                new Vector2(-325f, 0f));

            int[] depths = { 3, 4, 5 };
            for (int i = 0; i < depths.Length; i++)
            {
                int d = depths[i];
                float bx = -267f + i * 41f;
                CreatePillButton($"Depth_{d}", barCard, d.ToString(), new Vector2(36f, 36f), new Vector2(bx, 0f), InactivePillBg, TextPrimary,
                    out var btn, out var bg, out var txt);
                btn.onClick.AddListener(() => SetSearchDepth(d));
                _depthButtons[i] = btn;
                _depthButtonBgs[i] = bg;
                _depthButtonLabels[i] = txt;
            }

            // Compact starter toggle
            CreatePillButton("ToggleStarter", barCard, "Первый: Вы", new Vector2(124f, 36f), new Vector2(-84f, 0f), InactivePillBg, TextPrimary,
                out var starterBtn, out _starterBtnBg, out _starterBtnText);
            starterBtn.onClick.AddListener(ToggleStartingPlayer);

            // Analysis toggle
            CreatePillButton("ToggleAnalysis", barCard, "Анализ", new Vector2(88f, 36f), new Vector2(36f, 0f), InactivePillBg, TextPrimary,
                out var analysisBtn, out _analysisBtnBg, out _analysisBtnText);
            analysisBtn.onClick.AddListener(ToggleAnalysis);

            // Sound toggle
            CreatePillButton("ToggleSound", barCard, "Звук", new Vector2(80f, 36f), new Vector2(132f, 0f), InactivePillBg, TextPrimary,
                out var soundBtn, out _soundBtnBg, out _soundBtnText);
            soundBtn.onClick.AddListener(ToggleSound);

            // New Game primary button
            CreatePillButton("NewGame", barCard, "Новая игра", new Vector2(154f, 38f), new Vector2(284f, 0f), ActivePillBg, ActivePillText,
                out var newGameBtn, out _, out _);
            newGameBtn.onClick.AddListener(() =>
            {
                _sfx.PlayUIClick();
                StartNewGame(animateClear: true);
            });

            RefreshControlVisuals();
        }

        private void SetSearchDepth(int depth)
        {
            if (_searchDepth == depth)
            {
                return;
            }

            _sfx.PlayUIClick();
            _searchDepth = depth;
            RefreshControlVisuals();
        }

        private void ToggleStartingPlayer()
        {
            _sfx.PlayUIClick();
            _startingPlayer = _startingPlayer == Player.Human ? Player.AI : Player.Human;
            RefreshControlVisuals();
            StartNewGame(animateClear: true);
        }

        private void ToggleAnalysis()
        {
            _sfx.PlayUIClick();
            _showAnalysis = !_showAnalysis;
            RefreshControlVisuals();
            for (int col = 0; col < GameState.Columns; col++)
            {
                _columnScoreTexts[col].gameObject.SetActive(_showAnalysis);
            }

            _analysisSummaryObject.SetActive(_showAnalysis);
        }

        private void ToggleSound()
        {
            bool nextMuted = !_sfx.IsMuted;
            _sfx.SetMuted(nextMuted);
            if (!nextMuted)
            {
                _sfx.PlayUIClick();
            }

            RefreshControlVisuals();
        }

        private void RefreshControlVisuals()
        {
            int[] depths = { 3, 4, 5 };
            for (int i = 0; i < depths.Length; i++)
            {
                bool active = _searchDepth == depths[i];
                _depthButtonBgs[i].color = active ? ActivePillBg : InactivePillBg;
                _depthButtonLabels[i].color = active ? ActivePillText : TextPrimary;
            }

            _starterBtnText.text = _startingPlayer == Player.Human ? "Первый: Вы" : "Первый: ИИ";
            _starterBtnBg.color = InactivePillBg;
            _starterBtnText.color = TextPrimary;

            _analysisBtnBg.color = _showAnalysis ? ActivePillBg : InactivePillBg;
            _analysisBtnText.color = _showAnalysis ? ActivePillText : TextPrimary;

            _soundBtnBg.color = InactivePillBg;
            _soundBtnText.text = _sfx.IsMuted ? "Без звука" : "Звук";
            _soundBtnText.color = _sfx.IsMuted ? TextMuted : TextPrimary;
        }

        private void StartNewGame(bool animateClear)
        {
            _sessionId++;
            if (_turnCoroutine != null)
            {
                StopCoroutine(_turnCoroutine);
                _turnCoroutine = null;
            }

            if (_pulseCoroutine != null)
            {
                StopCoroutine(_pulseCoroutine);
                _pulseCoroutine = null;
            }

            _isGameOver = false;
            _isInputLocked = false;
            _state = new GameState(_startingPlayer);
            _lastMoveDotImage.color = new Color(1f, 1f, 1f, 0f);
            ClearAnalysisLabels();
            ClearWinningRings();

            if (animateClear && _placedDiscs.Count > 0)
            {
                StartCoroutine(ClearDiscsAndMaybeStartAI(_sessionId));
            }
            else
            {
                DestroyAllDiscsImmediate();
                BeginTurnIfNeeded();
            }
        }

        private IEnumerator ClearDiscsAndMaybeStartAI(int sessionId)
        {
            _isInputLocked = true;
            var discsToClear = new List<Image>(_placedDiscs.Values);
            _placedDiscs.Clear();

            float elapsed = 0f;
            const float duration = 0.14f;
            while (elapsed < duration)
            {
                if (sessionId != _sessionId)
                {
                    yield break;
                }

                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float scale = Mathf.Lerp(1f, 0.4f, t);
                foreach (Image img in discsToClear)
                {
                    if (img != null)
                    {
                        img.rectTransform.localScale = new Vector3(scale, scale, 1f);
                        Color c = img.color;
                        c.a = 1f - t;
                        img.color = c;
                    }
                }

                yield return null;
            }

            foreach (Image img in discsToClear)
            {
                if (img != null)
                {
                    Destroy(img.gameObject);
                }
            }

            if (sessionId == _sessionId)
            {
                _isInputLocked = false;
                BeginTurnIfNeeded();
            }
        }

        private void DestroyAllDiscsImmediate()
        {
            foreach (Image img in _placedDiscs.Values)
            {
                if (img != null)
                {
                    Destroy(img.gameObject);
                }
            }

            _placedDiscs.Clear();
        }

        private void BeginTurnIfNeeded()
        {
            if (_isGameOver)
            {
                return;
            }

            if (_state.CurrentTurn == Player.Human)
            {
                _isInputLocked = false;
                SetStatus("Ваш ход", HumanColor);
            }
            else
            {
                _isInputLocked = true;
                SetStatus("ИИ думает…", AIColor);
                _turnCoroutine = StartCoroutine(ExecuteAITurnRoutine(_sessionId));
            }
        }

        private void OnColumnHovered(int col)
        {
            if (_hoveredColumn != col)
            {
                _hoveredColumn = col;
                if (CanHumanMoveInColumn(col))
                {
                    _sfx.PlayHover();
                }
            }
        }

        private void OnColumnUnhovered(int col)
        {
            if (_hoveredColumn == col)
            {
                _hoveredColumn = -1;
            }
        }

        private void OnColumnClicked(int col)
        {
            TryPlayHumanMove(col);
        }

        private void HandleKeyboardShortcuts()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            if (kb == null)
            {
                return;
            }

            if (kb.rKey.wasPressedThisFrame)
            {
                _sfx.PlayUIClick();
                StartNewGame(animateClear: true);
                return;
            }

            if (kb.mKey.wasPressedThisFrame)
            {
                ToggleSound();
                return;
            }

            if (_isInputLocked || _isGameOver || _state.CurrentTurn != Player.Human)
            {
                return;
            }

            Key[] digitKeys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7 };
            Key[] numpadKeys = { Key.Numpad1, Key.Numpad2, Key.Numpad3, Key.Numpad4, Key.Numpad5, Key.Numpad6, Key.Numpad7 };
            for (int i = 0; i < GameState.Columns; i++)
            {
                if (kb[digitKeys[i]].wasPressedThisFrame || kb[numpadKeys[i]].wasPressedThisFrame)
                {
                    TryPlayHumanMove(i);
                    return;
                }
            }
#endif
        }

        private bool CanHumanMoveInColumn(int col)
        {
            return !_isInputLocked
                   && !_isGameOver
                   && _state != null
                   && _state.CurrentTurn == Player.Human
                   && col >= 0
                   && col < GameState.Columns
                   && _state.GetDropRow(col) >= 0;
        }

        private void TryPlayHumanMove(int col)
        {
            if (!CanHumanMoveInColumn(col))
            {
                return;
            }

            _isInputLocked = true;
            _turnCoroutine = StartCoroutine(PlayMoveAndContinueRoutine(col, _sessionId));
        }

        private IEnumerator PlayMoveAndContinueRoutine(int col, int sessionId)
        {
            Player mover = _state.CurrentTurn;
            GameState nextState = ConnectFourRules.ApplyMove(_state, col);
            _state = nextState;

            int targetRow = nextState.LastMoveRow;
            yield return AnimateDiscDropRoutine(col, targetRow, mover, sessionId);

            if (sessionId != _sessionId)
            {
                yield break;
            }

            GameResult result = ConnectFourRules.CheckTerminalState(_state, out List<(int col, int row)> winningCells);
            if (result != GameResult.Ongoing)
            {
                HandleGameOver(result, winningCells);
                yield break;
            }

            BeginTurnIfNeeded();
        }

        private IEnumerator ExecuteAITurnRoutine(int sessionId)
        {
            GameState snapshot = _state.Clone();
            int depth = _searchDepth;

            var sw = Stopwatch.StartNew();
            int chosenCol = -1;
            int nodes = 0;
            List<ColumnEvaluation> scores = null;

            Task searchTask = Task.Run(() =>
            {
                chosenCol = _ai.ChooseBestMove(snapshot, depth, out nodes, out scores);
            });

            float elapsed = 0f;
            const float minThinkDuration = 0.24f;
            while (!searchTask.IsCompleted || elapsed < minThinkDuration)
            {
                if (sessionId != _sessionId)
                {
                    yield break;
                }

                elapsed += Time.deltaTime;
                float pulse = 0.65f + 0.35f * Mathf.Sin(elapsed * 8f);
                _statusDot.color = new Color(AIColor.r, AIColor.g, AIColor.b, pulse);
                yield return null;
            }

            sw.Stop();
            if (sessionId != _sessionId)
            {
                yield break;
            }

            if (searchTask.IsFaulted)
            {
                UnityEngine.Debug.LogException(searchTask.Exception);
                yield break;
            }

            UpdateAnalysisLabels(scores, chosenCol, nodes, sw.ElapsedMilliseconds);

            if (chosenCol < 0)
            {
                yield break;
            }

            GameState nextState = ConnectFourRules.ApplyMove(_state, chosenCol);
            _state = nextState;

            yield return AnimateDiscDropRoutine(chosenCol, nextState.LastMoveRow, Player.AI, sessionId);

            if (sessionId != _sessionId)
            {
                yield break;
            }

            GameResult result = ConnectFourRules.CheckTerminalState(_state, out List<(int col, int row)> winningCells);
            if (result != GameResult.Ongoing)
            {
                HandleGameOver(result, winningCells);
                yield break;
            }

            BeginTurnIfNeeded();
        }

        private IEnumerator AnimateDiscDropRoutine(int col, int row, Player player, int sessionId)
        {
            _sfx.PlayDropWhoosh();

            var discGo = CreateUIObject($"Disc_{col}_{row}", _discsLayer);
            var discRect = discGo.GetComponent<RectTransform>();
            discRect.sizeDelta = new Vector2(DiscSize, DiscSize);

            Vector2 targetPos = GetCellPosition(col, row);
            float startY = PreviewY - BoardCenterY;
            discRect.anchoredPosition = new Vector2(targetPos.x, startY);
            discRect.localScale = new Vector3(0.92f, 0.92f, 1f);

            var discImg = discGo.AddComponent<Image>();
            discImg.sprite = _discSprite;
            discImg.color = player == Player.Human ? HumanColor : AIColor;
            discImg.raycastTarget = false;

            _placedDiscs[(col, row)] = discImg;

            float y = startY;
            float velocity = -120f;
            const float gravity = 5600f;

            while (y > targetPos.y)
            {
                if (sessionId != _sessionId)
                {
                    yield break;
                }

                float dt = Mathf.Min(Time.deltaTime, 0.033f);
                velocity -= gravity * dt;
                y += velocity * dt;

                float progress = Mathf.InverseLerp(startY, targetPos.y, y);
                float scale = Mathf.Lerp(0.92f, 1f, progress);
                discRect.localScale = new Vector3(scale, scale, 1f);

                if (y <= targetPos.y)
                {
                    y = targetPos.y;
                    discRect.anchoredPosition = new Vector2(targetPos.x, y);
                    break;
                }

                discRect.anchoredPosition = new Vector2(targetPos.x, y);
                yield return null;
            }

            bool isAI = player == Player.AI;
            _sfx.PlayDiscLand(row, isAI);

            float bounceVelocity = Mathf.Clamp(Mathf.Abs(velocity) * 0.16f, 95f, 220f);
            float bounceHeight = 0f;
            while (true)
            {
                if (sessionId != _sessionId)
                {
                    yield break;
                }

                float dt = Mathf.Min(Time.deltaTime, 0.033f);
                bounceVelocity -= gravity * 0.85f * dt;
                bounceHeight += bounceVelocity * dt;
                if (bounceHeight <= 0f)
                {
                    discRect.anchoredPosition = targetPos;
                    discRect.localScale = Vector3.one;
                    _sfx.PlayBounceTap(row);
                    break;
                }

                discRect.anchoredPosition = new Vector2(targetPos.x, targetPos.y + bounceHeight);
                yield return null;
            }

            _lastMoveDot.anchoredPosition = targetPos;
            _lastMoveDot.SetAsLastSibling();
            _lastMoveDotImage.color = new Color(1f, 1f, 1f, 0.85f);
        }

        private void HandleGameOver(GameResult result, List<(int col, int row)> winningCells)
        {
            _isGameOver = true;
            _isInputLocked = true;

            if (result == GameResult.HumanWin)
            {
                _humanScore++;
                SetStatus("Победа!", AccentGreen);
                _sfx.PlayWin();
                HighlightWinningLine(winningCells);
            }
            else if (result == GameResult.AIWin)
            {
                _aiScore++;
                SetStatus("Победа ИИ", AIColor);
                _sfx.PlayLose();
                HighlightWinningLine(winningCells);
            }
            else
            {
                SetStatus("Ничья", TextMuted);
                _sfx.PlayDraw();
            }

            _scoreText.text = $"{_humanScore} : {_aiScore}";
        }

        private void HighlightWinningLine(List<(int col, int row)> winningCells)
        {
            if (winningCells == null || winningCells.Count == 0)
            {
                return;
            }

            var winSet = new HashSet<(int, int)>(winningCells);

            foreach (KeyValuePair<(int col, int row), Image> kvp in _placedDiscs)
            {
                if (!winSet.Contains(kvp.Key) && kvp.Value != null)
                {
                    Color c = kvp.Value.color;
                    c.a = 0.48f;
                    kvp.Value.color = c;
                }
            }

            ClearWinningRings();
            foreach ((int col, int row) cell in winningCells)
            {
                var ringGo = CreateUIObject($"WinRing_{cell.col}_{cell.row}", _winRingsLayer);
                var ringRect = ringGo.GetComponent<RectTransform>();
                ringRect.sizeDelta = new Vector2(DiscSize + 10f, DiscSize + 10f);
                ringRect.anchoredPosition = GetCellPosition(cell.col, cell.row);
                var ringImg = ringGo.AddComponent<Image>();
                ringImg.sprite = _ringSprite;
                ringImg.color = Color.white;
                ringImg.raycastTarget = false;
                _activeWinRings.Add(ringImg);
            }

            _pulseCoroutine = StartCoroutine(PulseWinningRingsRoutine(winningCells, _sessionId));
        }

        private IEnumerator PulseWinningRingsRoutine(List<(int col, int row)> winningCells, int sessionId)
        {
            float t = 0f;
            while (sessionId == _sessionId && _isGameOver)
            {
                t += Time.deltaTime;
                for (int i = 0; i < _activeWinRings.Count; i++)
                {
                    Image ring = _activeWinRings[i];
                    if (ring == null)
                    {
                        continue;
                    }

                    float wave = Mathf.Sin(t * 4.2f - i * 0.45f);
                    float ringScale = 1f + 0.06f * wave;
                    ring.rectTransform.localScale = new Vector3(ringScale, ringScale, 1f);
                    Color rc = ring.color;
                    rc.a = 0.72f + 0.28f * wave;
                    ring.color = rc;

                    if (i < winningCells.Count && _placedDiscs.TryGetValue(winningCells[i], out Image disc) && disc != null)
                    {
                        float discScale = 1f + 0.045f * wave;
                        disc.rectTransform.localScale = new Vector3(discScale, discScale, 1f);
                    }
                }

                yield return null;
            }
        }

        private void ClearWinningRings()
        {
            foreach (Image ring in _activeWinRings)
            {
                if (ring != null)
                {
                    Destroy(ring.gameObject);
                }
            }

            _activeWinRings.Clear();
        }

        private void UpdateHoverPreview()
        {
            bool showPreview = CanHumanMoveInColumn(_hoveredColumn);
            for (int col = 0; col < GameState.Columns; col++)
            {
                float targetAlpha = (showPreview && col == _hoveredColumn) ? HoverStripColor.a : 0f;
                Color c = _columnHighlightStrips[col].color;
                c.a = Mathf.Lerp(c.a, targetAlpha, 1f - Mathf.Exp(-18f * Time.deltaTime));
                _columnHighlightStrips[col].color = c;
            }

            if (showPreview)
            {
                float targetX = GetColumnX(_hoveredColumn);
                if (!_hoverPreviewVisible)
                {
                    _hoverPreviewX = targetX;
                    _hoverPreviewVisible = true;
                }
                else
                {
                    _hoverPreviewX = Mathf.Lerp(_hoverPreviewX, targetX, 1f - Mathf.Exp(-22f * Time.deltaTime));
                }

                float bobY = Mathf.Sin(Time.time * 4.5f) * 4f;
                _hoverDiscRect.anchoredPosition = new Vector2(_hoverPreviewX, PreviewY + bobY);

                Color dc = _hoverDiscImage.color;
                dc.r = HumanColor.r;
                dc.g = HumanColor.g;
                dc.b = HumanColor.b;
                dc.a = Mathf.Lerp(dc.a, 0.78f, 1f - Mathf.Exp(-18f * Time.deltaTime));
                _hoverDiscImage.color = dc;
            }
            else
            {
                _hoverPreviewVisible = false;
                Color dc = _hoverDiscImage.color;
                dc.a = Mathf.Lerp(dc.a, 0f, 1f - Mathf.Exp(-22f * Time.deltaTime));
                _hoverDiscImage.color = dc;
            }
        }

        private void UpdateAnalysisLabels(List<ColumnEvaluation> scores, int chosenCol, int nodes, long elapsedMs)
        {
            ClearAnalysisLabels();
            if (scores == null)
            {
                return;
            }

            foreach (ColumnEvaluation eval in scores)
            {
                Text label = _columnScoreTexts[eval.Column];
                if (eval.Score >= MinimaxAI.WinScore)
                {
                    label.text = "+WIN";
                }
                else if (eval.Score <= -MinimaxAI.WinScore)
                {
                    label.text = "-LOSS";
                }
                else
                {
                    label.text = eval.Score > 0 ? $"+{eval.Score}" : eval.Score.ToString();
                }

                bool isChosen = eval.Column == chosenCol;
                label.color = isChosen ? Hex("#C78900") : TextMuted;
                label.fontStyle = isChosen ? FontStyle.Bold : FontStyle.Normal;
            }

            _analysisSummaryText.text = $"Ход {chosenCol + 1}  •  {nodes:N0} узл.  •  {elapsedMs} мс";
        }

        private void ClearAnalysisLabels()
        {
            for (int col = 0; col < GameState.Columns; col++)
            {
                if (_columnScoreTexts[col] != null)
                {
                    _columnScoreTexts[col].text = "—";
                    _columnScoreTexts[col].color = TextMuted;
                    _columnScoreTexts[col].fontStyle = FontStyle.Normal;
                }
            }

            if (_analysisSummaryText != null)
            {
                _analysisSummaryText.text = "—";
            }
        }

        private void SetStatus(string text, Color dotColor)
        {
            _statusText.text = text;
            _statusDot.color = dotColor;
        }

        private static float GetColumnX(int col)
        {
            return (col - (GameState.Columns - 1) * 0.5f) * CellStep;
        }

        private static Vector2 GetCellPosition(int col, int row)
        {
            float x = GetColumnX(col);
            float y = (row - (GameState.Rows - 1) * 0.5f) * CellStep;
            return new Vector2(x, y);
        }

        private static GameObject CreateUIObject(string name, Transform parent)
        {
            var go = new GameObject(name);
            var rect = go.AddComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.localScale = Vector3.one;
            return go;
        }

        private RectTransform CreateCard(string name, Transform parent, Vector2 size, Vector2 pos, Color fill, Color border)
        {
            var borderGo = CreateUIObject(name, parent);
            var borderRect = borderGo.GetComponent<RectTransform>();
            borderRect.sizeDelta = size;
            borderRect.anchoredPosition = pos;
            var borderImg = borderGo.AddComponent<Image>();
            borderImg.sprite = _roundedSprite;
            borderImg.type = Image.Type.Sliced;
            borderImg.color = border;
            borderImg.raycastTarget = false;

            var innerGo = CreateUIObject("Inner", borderRect);
            var innerRect = innerGo.GetComponent<RectTransform>();
            innerRect.sizeDelta = size - new Vector2(2f, 2f);
            innerRect.anchoredPosition = Vector2.zero;
            var innerImg = innerGo.AddComponent<Image>();
            innerImg.sprite = _roundedSprite;
            innerImg.type = Image.Type.Sliced;
            innerImg.color = fill;
            innerImg.raycastTarget = false;

            return innerRect;
        }

        private void CreatePillButton(
            string name,
            Transform parent,
            string label,
            Vector2 size,
            Vector2 pos,
            Color bgColor,
            Color textColor,
            out Button button,
            out Image background,
            out Text textComponent)
        {
            var go = CreateUIObject(name, parent);
            var rect = go.GetComponent<RectTransform>();
            rect.sizeDelta = size;
            rect.anchoredPosition = pos;

            background = go.AddComponent<Image>();
            background.sprite = _roundedSprite;
            background.type = Image.Type.Sliced;
            background.color = bgColor;

            button = go.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.95f, 0.95f, 0.95f, 1f);
            colors.pressedColor = new Color(0.86f, 0.86f, 0.86f, 1f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;

            textComponent = CreateOversampledText(
                "Label",
                rect,
                label,
                15,
                FontStyle.Bold,
                textColor,
                TextAnchor.MiddleCenter,
                size,
                Vector2.zero);
        }

        /// <summary>
        /// Creates a 3x-supersampled UI Text so glyphs render smoothly without pixelation at any window size.
        /// </summary>
        private Text CreateOversampledText(
            string name,
            Transform parent,
            string content,
            int fontSize,
            FontStyle style,
            Color color,
            TextAnchor alignment,
            Vector2 size,
            Vector2 anchoredPos)
        {
            var go = CreateUIObject(name, parent);
            var text = go.AddComponent<Text>();
            text.font = _uiFont;
            text.text = content;
            text.fontSize = fontSize * FontSupersample;
            text.fontStyle = style;
            text.color = color;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;

            RectTransform rect = text.rectTransform;
            rect.sizeDelta = size * FontSupersample;
            rect.anchoredPosition = anchoredPos;
            rect.localScale = new Vector3(1f / FontSupersample, 1f / FontSupersample, 1f);
            return text;
        }

        private static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out Color color) ? color : Color.magenta;
        }
    }
}
