using System.Collections.Generic;

namespace OpenAI
{
    // Portfolio excerpt from Assets/+---Code/I +---Scripts/II +---ChatGPT/ChatGPT_TMP.cs
    // Dispatches parsed LLM commands to the target squad controllers.
    public static class SquadCommandDispatcherExcerpt
    {
        private static readonly List<SquadController> SquadControllers = new();

        public static void SendCommandToSquad(Command command)
        {
            if (command.Squad == 0)
            {
                foreach (SquadController squadController in SquadControllers)
                {
                    squadController.receivedCommands.Enqueue(command);
                }
            }
            else
            {
                SquadController squadController = SquadControllers.Find(
                    controller => controller.GetSquadNumber() == command.Squad
                );

                if (squadController != null)
                {
                    squadController.receivedCommands.Enqueue(command);
                }
            }
        }

        public static void InvokeEvent()
        {
            foreach (SquadController squadController in SquadControllers)
            {
                squadController.onCommandReceived.Invoke();
            }
        }

        public static void AddSquadController(SquadController squadController)
        {
            SquadControllers.Add(squadController);
        }

        public static void RemoveSquadController(SquadController squadController)
        {
            SquadControllers.Remove(squadController);
        }
    }
}
