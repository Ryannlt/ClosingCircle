// The pad controls the panel reads, named for what they do in it. GameFacade maps them onto the game's gamepad
// elements, so nothing outside it needs the game's input types.

namespace ClosingCircle.Core
{
    public enum PadInput
    {
        Up,
        Down,
        Left,
        Right,
        Submit,
        Cancel,
        PreviousTab,
        NextTab,
        Backspace,
        Space,
        Confirm
    }
}
