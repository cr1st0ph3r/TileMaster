using Microsoft.Xna.Framework.Input;
using System.Collections.Generic;
using System.Linq;

namespace TileMaster.Helper
{
    /// <summary>
    /// Brings the input, which is read once per frame, to the steps of <see cref="FixedStepClock"/>. A frame can have no step:
    /// what is pressed then waits for the next one, even if it is released before. A frame can also have several: a click
    /// only counts in the first.
    /// </summary>
    public class StepInput
    {
        private KeyboardState _keyboard;
        private readonly HashSet<Keys> _pressedKeys = new HashSet<Keys>();
        private bool _isUseHeld;
        private bool _wasUsed;
        private bool _wasClicked;

        /// <summary>Call every frame.</summary>
        public void SetKeyboard(KeyboardState keyboard)
        {
            _keyboard = keyboard;
            _pressedKeys.UnionWith(keyboard.GetPressedKeys());
        }

        /// <summary>Call every frame, with the button that uses the selected item.</summary>
        /// <param name="isHeld">Whether it is down.</param>
        /// <param name="isClicked">Whether it was not in the last frame.</param>
        public void SetUse(bool isHeld, bool isClicked)
        {
            _isUseHeld = isHeld;
            _wasUsed |= isHeld;
            _wasClicked |= isClicked;
        }

        /// <summary>The keys for one step: those that are down, and those that were at any time since the last step.</summary>
        public KeyboardState TakeKeyboard()
        {
            _pressedKeys.UnionWith(_keyboard.GetPressedKeys());
            var state = new KeyboardState(_pressedKeys.ToArray());
            _pressedKeys.Clear();
            return state;
        }

        /// <summary>Whether the selected item is used in one step.</summary>
        /// <param name="isClick">Whether the button was pressed since the last step, instead of being held from before.</param>
        public bool TakeUse(out bool isClick)
        {
            bool isUsed = _isUseHeld || _wasUsed;
            isClick = _wasClicked;
            _wasUsed = _wasClicked = false;
            return isUsed;
        }

        public void ClearUse() => _isUseHeld = _wasUsed = _wasClicked = false;

        public void Clear()
        {
            ClearUse();
            _keyboard = default;
            _pressedKeys.Clear();
        }
    }
}
