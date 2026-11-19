using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TteokBangatgan.Phone
{
    /// <summary>
    /// 이스터에그 미니게임: 수박게임(Suika 스타일). 과일을 떨어뜨려 같은 과일끼리 합쳐 수박을 만든다.
    /// 자체 캔버스를 만들고 자체 물리(중력·벽·충돌·합치기)를 돌린다.
    /// </summary>
    public class SuikaGame : MonoBehaviour
    {
        const int FieldW = 500;
        const int FieldH = 720;
        const float Gravity = -1600f;
        const float MaxSpeed = 900f;
        const int MaxFruits = 90;

        static readonly string[] Names =
            { "체리", "딸기", "포도", "귤", "사과", "배", "복숭아", "파인애플", "멜론", "수박" };

        static readonly Color[] Colors =
        {
            new Color(0.78f, 0.16f, 0.16f),   // 체리
            new Color(0.94f, 0.33f, 0.33f),   // 딸기
            new Color(0.56f, 0.14f, 0.67f),   // 포도
            new Color(0.96f, 0.49f, 0.00f),   // 귤
            new Color(0.85f, 0.26f, 0.09f),   // 사과
            new Color(0.99f, 0.85f, 0.21f),   // 배
            new Color(0.96f, 0.56f, 0.69f),   // 복숭아
            new Color(0.98f, 0.66f, 0.14f),   // 파인애플
            new Color(0.26f, 0.63f, 0.28f),   // 멜론
            new Color(0.18f, 0.49f, 0.20f),   // 수박
        };

        static readonly int[] Scores = { 1, 3, 6, 10, 15, 21, 28, 36, 45, 55 };

        class Fruit
        {
            public RectTransform rt;
            public Image img;
            public int tier;
            public float x, y, vx, vy, r;
            public bool dropped;
            public bool dead;
        }

        RectTransform _field;
        Text _scoreText;
        Text _hintText;
        Text _gameOverText;
        Button _restartButton;
        readonly List<Fruit> _fruits = new List<Fruit>();
        Fruit _current;
        int _score;
        bool _gameOver;
        bool _armed;   // 드롭한 뒤 한 프레임 지연용

        public static SuikaGame Create()
        {
            var go = new GameObject("SuikaGame", typeof(SuikaGame));
            var game = go.GetComponent<SuikaGame>();
            game.Init();
            return game;
        }

        void Init()
        {
            var canvasGo = new GameObject("SuikaCanvas",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 300;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            var root = (RectTransform)canvasGo.transform;

            var dim = UiFactory.Panel(root, "Dim", new Color(0f, 0f, 0f, 0.82f));
            dim.raycastTarget = true;
            UiFactory.Stretch((RectTransform)dim.transform);

            var title = UiFactory.Label(root, "Title", "수박게임", 40, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            var titleRt = (RectTransform)title.transform;
            titleRt.anchorMin = titleRt.anchorMax = new Vector2(0.5f, 1f);
            titleRt.pivot = new Vector2(0.5f, 1f);
            titleRt.sizeDelta = new Vector2(400f, 64f);
            titleRt.anchoredPosition = new Vector2(0f, -46f);

            var close = UiFactory.Button(root, "Close", "✕", 34, new Color(1f, 1f, 1f, 0.15f), Color.white,
                () => Destroy(gameObject), 22);
            var closeRt = (RectTransform)close.transform;
            closeRt.anchorMin = closeRt.anchorMax = new Vector2(1f, 1f);
            closeRt.pivot = new Vector2(1f, 1f);
            closeRt.sizeDelta = new Vector2(88f, 88f);
            closeRt.anchoredPosition = new Vector2(-36f, -40f);

            _scoreText = UiFactory.Label(root, "Score", "점수 0", 30, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
            var scRt = (RectTransform)_scoreText.transform;
            scRt.anchorMin = scRt.anchorMax = new Vector2(0f, 1f);
            scRt.pivot = new Vector2(0f, 1f);
            scRt.sizeDelta = new Vector2(400f, 64f);
            scRt.anchoredPosition = new Vector2(40f, -46f);

            _hintText = UiFactory.Label(root, "Hint", "마우스를 움직이고 클릭해서 떨어뜨리세요", 24, new Color(1f, 1f, 1f, 0.7f), TextAnchor.MiddleCenter);
            var hintRt = (RectTransform)_hintText.transform;
            hintRt.anchorMin = hintRt.anchorMax = new Vector2(0.5f, 0f);
            hintRt.pivot = new Vector2(0.5f, 0f);
            hintRt.sizeDelta = new Vector2(900f, 48f);
            hintRt.anchoredPosition = new Vector2(0f, 40f);

            // 플레이필드
            var field = UiFactory.Panel(root, "Field", new Color(1f, 1f, 1f, 0.08f), true, 24);
            _field = (RectTransform)field.transform;
            _field.anchorMin = _field.anchorMax = new Vector2(0.5f, 0.5f);
            _field.pivot = new Vector2(0f, 0f);   // 로컬 (0,0) = 좌하단
            _field.sizeDelta = new Vector2(FieldW, FieldH);
            _field.anchoredPosition = new Vector2(-FieldW / 2f, -FieldH / 2f - 20f);

            SpawnCurrent();
        }

        void Update()
        {
            if (_gameOver) return;

            if (_current != null)
            {
                Vector2 local;
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_field, Input.mousePosition, null, out local))
                {
                    float r = _current.r;
                    _current.x = Mathf.Clamp(local.x, r, FieldW - r);
                    _current.y = FieldH - r;
                    _current.rt.anchoredPosition = new Vector2(_current.x, _current.y);
                }
            }

            if (!_armed && Input.GetMouseButtonDown(0) &&
                RectTransformUtility.RectangleContainsScreenPoint(_field, Input.mousePosition))
            {
                DropCurrent();
                _armed = true;
            }
            if (_armed && Input.GetMouseButtonUp(0)) _armed = false;

            float dt = Mathf.Min(Time.deltaTime, 1f / 30f);
            StepPhysics(dt);
            DetectMerge();
            CheckOverflow();
        }

        void StepPhysics(float dt)
        {
            for (int i = 0; i < _fruits.Count; i++)
            {
                var f = _fruits[i];
                if (f.dead || !f.dropped) continue;

                f.vy += Gravity * dt;
                f.vy = Mathf.Max(f.vy, -MaxSpeed);
                f.x += f.vx * dt;
                f.y += f.vy * dt;

                if (f.x - f.r < 0f) { f.x = f.r; f.vx = Mathf.Abs(f.vx) * 0.3f; }
                if (f.x + f.r > FieldW) { f.x = FieldW - f.r; f.vx = -Mathf.Abs(f.vx) * 0.3f; }
                if (f.y - f.r < 0f) { f.y = f.r; f.vy = 0f; }

                f.rt.anchoredPosition = new Vector2(f.x, f.y);
            }

            // 과일 간 충돌 분리(위치 보정)
            for (int i = 0; i < _fruits.Count; i++)
            {
                for (int j = i + 1; j < _fruits.Count; j++)
                {
                    var a = _fruits[i];
                    var b = _fruits[j];
                    if (a.dead || b.dead || !a.dropped || !b.dropped) continue;

                    float dx = b.x - a.x;
                    float dy = b.y - a.y;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float minDist = a.r + b.r;
                    if (dist < minDist && dist > 0.0001f)
                    {
                        float overlap = minDist - dist;
                        float nx = dx / dist;
                        float ny = dy / dist;
                        a.x -= nx * overlap * 0.5f;
                        a.y -= ny * overlap * 0.5f;
                        b.x += nx * overlap * 0.5f;
                        b.y += ny * overlap * 0.5f;

                        a.x = Mathf.Clamp(a.x, a.r, FieldW - a.r);
                        b.x = Mathf.Clamp(b.x, b.r, FieldW - b.r);
                        a.y = Mathf.Max(a.y, a.r);
                        b.y = Mathf.Max(b.y, b.r);
                    }
                }
            }
        }

        void DetectMerge()
        {
            for (int i = 0; i < _fruits.Count; i++)
            {
                for (int j = i + 1; j < _fruits.Count; j++)
                {
                    var a = _fruits[i];
                    var b = _fruits[j];
                    if (a.dead || b.dead || !a.dropped || !b.dropped) continue;
                    if (a.tier != b.tier) continue;

                    float dx = b.x - a.x;
                    float dy = b.y - a.y;
                    if (dx * dx + dy * dy < (a.r + b.r) * (a.r + b.r))
                    {
                        Merge(a, b);
                        return; // 한 프레임에 한 쌍만 처리
                    }
                }
            }
        }

        void Merge(Fruit a, Fruit b)
        {
            int tier = a.tier;
            float mx = (a.x + b.x) / 2f;
            float my = (a.y + b.y) / 2f;

            a.dead = true;
            b.dead = true;
            Destroy(a.rt.gameObject);
            Destroy(b.rt.gameObject);

            _score += Scores[tier];
            _scoreText.text = "점수 " + _score;

            if (tier >= Names.Length - 1)
            {
                // 수박 + 수박 = 소멸
                return;
            }

            var f = CreateFruit(tier + 1, mx, my);
            f.dropped = true;
            f.vy = -120f;
            f.vx = UnityEngine.Random.Range(-60f, 60f);
            _fruits.Add(f);
        }

        void SpawnCurrent()
        {
            int tier = UnityEngine.Random.Range(0, 5); // 체리~사과 위주
            float r = Radius(tier);
            _current = CreateFruit(tier, FieldW / 2f, FieldH - r);
        }

        void DropCurrent()
        {
            if (_current == null) return;
            _current.dropped = true;
            _fruits.Add(_current);
            _current = null;
            SpawnCurrent();
        }

        Fruit CreateFruit(int tier, float x, float y)
        {
            float r = Radius(tier);
            var img = UiFactory.Panel(_field, "Fruit_" + tier, Colors[tier]);
            img.sprite = UiSprites.Circle(128);
            img.type = Image.Type.Simple;
            var rt = (RectTransform)img.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(.5f, .5f);
            rt.sizeDelta = new Vector2(r * 2f, r * 2f);
            rt.anchoredPosition = new Vector2(x, y);

            var label = UiFactory.Label(rt, "L", Names[tier], Mathf.RoundToInt(r * 0.55f), Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.Stretch((RectTransform)label.transform, 4, 4, 4, 4);

            return new Fruit { rt = rt, img = img, tier = tier, x = x, y = y, r = r };
        }

        void CheckOverflow()
        {
            for (int i = 0; i < _fruits.Count; i++)
            {
                var f = _fruits[i];
                if (f.dead || !f.dropped) continue;
                if (f.y > FieldH + 60f) { GameOver(); return; }
            }
            if (_fruits.Count > MaxFruits) GameOver();
        }

        void GameOver()
        {
            if (_gameOver) return;
            _gameOver = true;

            _gameOverText = UiFactory.Label(_field.parent, "GameOver", "게임 오버 — 점수 " + _score, 36, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            var rt = (RectTransform)_gameOverText.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(800f, 80f);
            rt.anchoredPosition = Vector2.zero;

            _restartButton = UiFactory.Button(_field.parent, "Restart", "다시 시작", 30, PhoneTheme.LineGreen, Color.white, Restart, 24);
            var bRt = (RectTransform)_restartButton.transform;
            bRt.anchorMin = bRt.anchorMax = new Vector2(0.5f, 0.5f);
            bRt.pivot = new Vector2(0.5f, 0.5f);
            bRt.sizeDelta = new Vector2(280f, 90f);
            bRt.anchoredPosition = new Vector2(0f, -110f);
        }

        void Restart()
        {
            foreach (var f in _fruits) if (!f.dead) Destroy(f.rt.gameObject);
            _fruits.Clear();
            if (_current != null) Destroy(_current.rt.gameObject);
            _current = null;
            _score = 0;
            _scoreText.text = "점수 0";
            _gameOver = false;
            if (_gameOverText != null) Destroy(_gameOverText.gameObject);
            if (_restartButton != null) Destroy(_restartButton.gameObject);
            SpawnCurrent();
        }

        static float Radius(int tier) => 16f + tier * 7f;
    }
}
