using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace TteokBangatgan.Phone.Games
{
    /// <summary>
    /// PC 키보드와 스마트폰 터치 컨트롤을 원본 TempleOS 입력 이벤트(누름/뗌/홀드)로 변환하는 어댑터.
    /// 게임 로직은 입력 장치(키보드 vs 터치)를 알 필요 없이 동일한 이벤트를 소비한다.
    /// </summary>
    public sealed class GameInputAdapter
    {
        bool _kbAction;
        bool _touchAction;
        bool _prevActionHeld;

        bool _kbLeft, _kbRight, _kbUp, _kbDown;
        bool _touchLeft, _touchRight, _touchUp, _touchDown;

        public bool ActionDown { get; private set; }
        public bool ActionUp { get; private set; }
        public bool ActionHeld => _kbAction || _touchAction;

        public bool LeftHeld => _kbLeft || _touchLeft;
        public bool RightHeld => _kbRight || _touchRight;
        public bool UpHeld => _kbUp || _touchUp;
        public bool DownHeld => _kbDown || _touchDown;

        public bool RestartPressed { get; private set; }
        public bool ExitPressed { get; private set; }
        public bool NewPressed { get; private set; }
        public bool SkiMode { get; set; }
        public int DirectionX => LeftHeld ? -1 : RightHeld ? 1 : 0;
        public int DirectionY => UpHeld ? -1 : DownHeld ? 1 : 0;
        bool _queuedNew;
        public void TriggerNew() => _queuedNew = true;
        public void SetTouchDirection(int dx, int dy)
        {
            _touchLeft = dx < 0; _touchRight = dx > 0;
            _touchUp = dy < 0; _touchDown = dy > 0;
        }

        bool _queuedRestart;
        bool _queuedExit;

        public void SetTouchAction(bool pressed) => _touchAction = pressed;
        public void SetTouchDirection(int dx, int dy, bool pressed)
        {
            if (dx < 0) _touchLeft = pressed;
            if (dx > 0) _touchRight = pressed;
            if (dy < 0) _touchUp = pressed;
            if (dy > 0) _touchDown = pressed;
        }
        public void TriggerRestart() => _queuedRestart = true;
        public void TriggerExit() => _queuedExit = true;

        /// <summary>세션 시작·종료 시 이전 게임의 입력 상태가 남지 않도록 완전히 초기화한다.</summary>
        public void ResetAll()
        {
            _kbAction = _touchAction = _prevActionHeld = false;
            _kbLeft = _kbRight = _kbUp = _kbDown = false;
            _touchLeft = _touchRight = _touchUp = _touchDown = false;
            ActionDown = ActionUp = RestartPressed = ExitPressed = false;
            _queuedRestart = _queuedExit = false;
            _queuedNew = NewPressed = false;
        }

        /// <summary>프레임당 1회 호출해 키보드 + 터치 상태를 폴링하고 엣지 이벤트를 갱신한다.</summary>
        public void PollFrame(bool pollKeyboard = true)
        {
            RestartPressed = _queuedRestart;
            ExitPressed = _queuedExit;
            NewPressed = _queuedNew;
            _queuedNew = false;
            _queuedRestart = false;
            _queuedExit = false;

            if (pollKeyboard)
            {
                _kbAction = Input.GetKey(KeyCode.Space);
                _kbLeft = Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A);
                _kbRight = Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D);
                _kbUp = Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W);
                _kbDown = Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S);

                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
                {
                    if (SkiMode) NewPressed = true;
                    else RestartPressed = true;
                }
                if (Input.GetKeyDown(KeyCode.Escape))
                    ExitPressed = true;
            }

            bool held = ActionHeld;
            ActionDown = ! _prevActionHeld && held;
            ActionUp = _prevActionHeld && !held;
            _prevActionHeld = held;
        }
    }

    /// <summary>
    /// 터치/마우스 누름과 뗌을 즉시 전달하는 홀드 버튼 컴포넌트 (Flap/Glide 등 길게 누르기 보존).
    /// </summary>
    public sealed class TouchHoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public Action<bool> OnStateChanged;
        bool _pressed;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_pressed) return;
            _pressed = true;
            OnStateChanged?.Invoke(true);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            Release();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            // 드래그로 버튼 밖으로 나갔을 때도 뗌 처리해 키가 눌린 채 고착되는 현상을 방지한다.
            Release();
        }

        void OnDisable() => Release();

        void Release()
        {
            if (!_pressed) return;
            _pressed = false;
            OnStateChanged?.Invoke(false);
        }
    }
}
