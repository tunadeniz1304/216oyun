using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace HouseEdge.UI
{
    // Input System adaptörü (D-08): yalnızca klavye dinler, mouse/pointer girdisi yoktur.
    // NOT: Bu dosya dotnet doğrulama derlemesine dahil değildir (InputSystem assembly'si
    // scratchpad projede referanslanmaz); Unity Editor'de derlenir. Bkz. PR notu.
    public class KeyboardReflexInputAdapter : MonoBehaviour, IKeyboardReflexInputSource
    {
        private bool _confirmBuffered;
        private readonly StringBuilder _typed = new StringBuilder();

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame)
                _confirmBuffered = true;
            foreach (KeyControl keyControl in keyboard.allKeys)
            {
                if (!keyControl.wasPressedThisFrame) continue;
                char c = MapKey(keyControl.keyCode);
                if (c != '\0') _typed.Append(c);
            }
        }

        public bool ConsumeConfirmPressed()
        {
            bool value = _confirmBuffered;
            _confirmBuffered = false;
            return value;
        }

        public string ConsumeTypedText()
        {
            string value = _typed.ToString();
            _typed.Clear();
            return value;
        }

        public void Reset()
        {
            _confirmBuffered = false;
            _typed.Clear();
        }

        private static char MapKey(Key key)
        {
            if (key >= Key.A && key <= Key.Z) return (char)('a' + (key - Key.A));
            if (key >= Key.Digit0 && key <= Key.Digit9) return (char)('0' + (key - Key.Digit0));
            return '\0';
        }
    }
}
