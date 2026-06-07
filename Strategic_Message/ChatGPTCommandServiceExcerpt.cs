using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OpenAI
{
    // Portfolio excerpt from Assets/+---Code/I +---Scripts/II +---ChatGPT/ChatGPT_TMP.cs
    // Handles user input, OpenAI API calls, response parsing, and command dispatching.
    public class ChatGPTCommandServiceExcerpt : MonoBehaviour
    {
        [SerializeField] private TMP_InputField inputField;
        [SerializeField] private Button button;

        private readonly List<Command> commands = new();
        private readonly List<ChatMessage> messages = new();
        private readonly List<string> receivedMessages = new();

        // Public portfolio version. The original project used a real key during development.
        private readonly OpenAIApi openai = new("YOUR_OPENAI_API_KEY");

        private string prompt = PromptDesignExcerpt.CommandPrompt;

        private void Start()
        {
            button.onClick.AddListener(SendReply);
            inputField.onEndEdit.AddListener(HandleEnterInput);
        }

        private async void SendReply()
        {
            var newMessage = new ChatMessage
            {
                Role = "user",
                Content = inputField.text
            };

            if (messages.Count == 0)
            {
                newMessage.Content = prompt + "\n" + inputField.text;
            }

            messages.Add(newMessage);

            button.enabled = false;
            inputField.text = "";
            inputField.enabled = false;

            var completionResponse = await openai.CreateChatCompletion(
                new CreateChatCompletionRequest
                {
                    Model = "gpt-4o",
                    Messages = messages
                }
            );

            if (completionResponse.Choices != null && completionResponse.Choices.Count > 0)
            {
                var message = completionResponse.Choices[0].Message;
                message.Content = message.Content.Trim();

                messages.Add(message);
                receivedMessages.Add(message.Content);

                List<Command> parsedCommands = CommandParserExcerpt.GetCommands(message);

                foreach (Command command in parsedCommands)
                {
                    SquadCommandDispatcherExcerpt.SendCommandToSquad(command);
                }

                SquadCommandDispatcherExcerpt.InvokeEvent();
            }
            else
            {
                Debug.LogWarning("No text was generated from this prompt.");
            }

            button.enabled = true;
            inputField.enabled = true;
            inputField.ActivateInputField();
        }

        private void HandleEnterInput(string userInput)
        {
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                UIManager.Instance.TweenCommandUISendButton();
                SendReply();
            }
        }

        public List<string> GetReceivedMessages()
        {
            return receivedMessages;
        }
    }
}
