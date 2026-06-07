namespace OpenAI
{
    // Portfolio excerpt from Assets/+---Code/I +---Scripts/II +---ChatGPT/ChatGPT_TMP.cs
    // Prompt used to constrain LLM output into a Unity-executable command schema.
    public static class PromptDesignExcerpt
    {
        public const string CommandPrompt =
            "Answer according to the following conditions. " +
            "1. Answer with [number of commands][position][direction][order][squad]. " +
            "2. Put each element, excluding the number of commands and squads, in the form of a list. " +
            "3. Put the position in {x-coordinate, y-coordinate} format. " +
            "4. If you move to coordinate-based, set the direction value to 0. " +
            "5. Directions are numbers from 0 to 4: stop=0, forward=1, right=2, backward=3, left=4. " +
            "6. Stop is order 0, position {0, 0}, direction 0. " +
            "7. Move is order 1, with either destination coordinates or direction value. " +
            "8. Hold is order 2, position {0, 0}, direction 0. " +
            "9. Attack is order 3, with either destination coordinates or direction value. " +
            "10. Maintenance is order 4, position {0, 0}, direction 0. " +
            "11. Support is order 5, and the squad to support is stored in the x-coordinate. " +
            "12. Return is order 6, position {0, 0}, direction 0. " +
            "13. Unknown commands are order 7. " +
            "14. If the command targets every squad, output squad as 0. " +
            "15. Direction coordinates: 3 o'clock={168, 11}, 6 o'clock={-6, -153}, " +
            "9 o'clock={-177, -5}, 12 o'clock={-13, 171}. " +
            "Examples: " +
            "3번 스쿼드 100,100 공격 => [1][{100, 100}][0][3][3], " +
            "1번 스쿼드 10,10 이동 후 5,5로 이동 => [2][{10, 10}, {5, 5}][0, 0][1, 1][1, 1], " +
            "4번 스쿼드 3번 스쿼드 지원해줘 => [1][{3, 0}][0][5][4], " +
            "모든 스쿼드 정비하고 복귀해 => [2][{0, 0}, {0, 0}][0, 0][4, 6][0, 0], " +
            "전군 6시방향 공격해 => [1][{-6, -153}][0][3][0].";
    }
}
