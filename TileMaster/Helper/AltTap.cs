using Microsoft.Xna.Framework.Input;

namespace TileMaster.Helper
{
    /// <summary>
    /// Tells when the Alt key was pressed on its own. It counts when it is released, so that Alt + Tab and other shortcuts
    /// of the system do nothing in the game.
    /// </summary>
    public class AltTap
    {
        private static readonly Keys[] ShortcutKeys = { Keys.Tab, Keys.Enter, Keys.F4, Keys.Escape };

        private bool _wasDown;
        private bool _isShortcut;

        /// <summary>Call every frame.</summary>
        /// <param name="isListening">Whether the game takes keys: false in another window, or while a command is typed.</param>
        /// <returns>Whether the key was just released, with nothing else pressed.</returns>
        public bool Update(KeyboardState keyboard, bool isListening)
        {
            bool isDown = keyboard.IsKeyDown(Keys.LeftAlt) || keyboard.IsKeyDown(Keys.RightAlt);
            if (isDown && !_wasDown) _isShortcut = false;
            if (!isListening) _isShortcut = true;
            foreach (var key in ShortcutKeys)
            {
                if (isDown && keyboard.IsKeyDown(key)) _isShortcut = true;
            }

            bool isTap = _wasDown && !isDown && !_isShortcut;
            _wasDown = isDown;
            return isTap;
        }
    }
}
