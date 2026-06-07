using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace OpenAI
{
    // Portfolio excerpt from Assets/+---Code/I +---Scripts/II +---ChatGPT/ChatGPT_TMP.cs
    // Converts the LLM response string into executable command objects.
    public static class CommandParserExcerpt
    {
        public static List<Command> GetCommands(ChatMessage message)
        {
            var commands = new List<Command>();

            string[] commandParts = message.Content.Split(
                new[] { '[', ']' },
                StringSplitOptions.RemoveEmptyEntries
            );

            var numericArrays = new List<int[]>();

            foreach (string part in commandParts)
            {
                var numbers = new List<int>();
                MatchCollection matches = Regex.Matches(part, @"-?\d+");

                foreach (Match match in matches)
                {
                    numbers.Add(int.Parse(match.Value));
                }

                numericArrays.Add(numbers.ToArray());
            }

            int commandCount = numericArrays[0][0];

            for (int i = 0; i < commandCount; i++)
            {
                var position = new Vector2(
                    numericArrays[1][i * 2],
                    numericArrays[1][(i * 2) + 1]
                );

                var command = new Command(
                    position,
                    numericArrays[2][i],
                    numericArrays[3][i],
                    numericArrays[4][i]
                );

                Debug.Log(
                    $"Position: {command.Pos}, Direction: {command.Dir}, " +
                    $"Action: {command.Action}, Squad: {command.Squad}"
                );

                if (command.Action >= 0 && command.Action <= 6)
                {
                    commands.Add(command);
                }
            }

            return commands;
        }
    }

    public class Command
    {
        public Vector2 Pos { get; }
        public int Dir { get; }
        public int Action { get; }
        public int Squad { get; }

        public Command(Vector2 pos, int dir, int action, int squad)
        {
            Pos = pos;
            Dir = dir;
            Action = action;
            Squad = squad;
        }
    }
}
