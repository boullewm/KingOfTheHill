
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Photon.Pun;
using Photon.Realtime;
using ExitGames.Client.Photon;

public class ChatManager : MonoBehaviourPunCallbacks, IOnEventCallback
{
    public static ChatManager Instance { get; private set; }

    [Header("Chat UI")]
    public TMP_Text chatMessagesText;
    public TMP_InputField chatInputField;
    public TMP_Dropdown chatChannelDropdown;
    public Button sendChatButton;
    public ScrollRect chatScrollView;
    public CanvasGroup chatCanvasGroup;

    [Header("Chat Settings")]
    [SerializeField] private int maxMessages = 50;
    [SerializeField] private int maxMessageLength = 150;

    [Header("Visibility Settings")]
    [SerializeField] private bool hideWhenNotTyping = false;
    [SerializeField] private float messageDisplayDuration = 5f;
    [SerializeField] private float notificationOpacity = 0.75f;

    private const byte ChatEventCode = 50;

    private readonly List<string> messages =
        new List<string>();

    private Coroutine scrollCoroutine;
    private Coroutine hideChatCoroutine;

    private bool isChatOpen;
    private int lastClosedFrame = -1;

    public bool IsTyping =>
        (hideWhenNotTyping && isChatOpen) ||
        (chatInputField != null && chatInputField.isFocused);

    private bool HasMatchEnded =>
        HillManager.Instance != null &&
        HillManager.Instance.IsMatchFinished;

    private void Awake()
    {
        Instance = this;

        if (chatCanvasGroup == null)
        {
            chatCanvasGroup = GetComponent<CanvasGroup>();
        }
    }

    private void Start()
    {
        chatMessagesText.text = "";

        chatInputField.characterLimit = maxMessageLength;

        sendChatButton.onClick.AddListener(
            SubmitChatMessage
        );

        chatInputField.onSubmit.AddListener(
            OnInputSubmitted
        );

        AddSystemMessage("Welcome to the chat!");

        if (hideWhenNotTyping)
        {
            CloseChat();
        }
        else
        {
            SetChatVisibility(true, true);
        }
    }

    private void OnDestroy()
    {
        if (sendChatButton != null)
        {
            sendChatButton.onClick.RemoveListener(
                SubmitChatMessage
            );
        }

        if (chatInputField != null)
        {
            chatInputField.onSubmit.RemoveListener(
                OnInputSubmitted
            );
        }

        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void LateUpdate()
    {
        if (!PhotonNetwork.InRoom)
            return;

        if (hideWhenNotTyping && HasMatchEnded)
        {
            if (isChatOpen ||
                hideChatCoroutine != null ||
                chatCanvasGroup.alpha > 0f)
            {
                CloseChat();
            }

            return;
        }

        // Prevent Enter from immediately reopening chat.
        if (Time.frameCount == lastClosedFrame)
            return;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (IsTyping ||
                (hideWhenNotTyping &&
                 chatCanvasGroup.alpha > 0f))
            {
                CloseChat();
                return;
            }
        }

        if (Input.GetKeyDown(KeyCode.Return) ||
            Input.GetKeyDown(KeyCode.KeypadEnter))
        {
            if (hideWhenNotTyping)
            {
                if (!isChatOpen)
                {
                    OpenChat();
                }
            }
            else if (!chatInputField.isFocused)
            {
                OpenChat();
            }
        }
    }

    public void OpenChat()
    {
        if (!PhotonNetwork.InRoom)
            return;

        if (hideWhenNotTyping && HasMatchEnded)
            return;

        StopHideTimer();

        isChatOpen = true;

        SetChatVisibility(true, true);

        chatInputField.Select();
        chatInputField.ActivateInputField();

        ScrollToBottom();
    }

    public void CloseChat()
    {
        lastClosedFrame = Time.frameCount;

        StopHideTimer();

        isChatOpen = false;

        chatInputField.text = "";
        chatInputField.DeactivateInputField();

        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }

        if (hideWhenNotTyping)
        {
            SetChatVisibility(false, false);
        }
        else
        {
            SetChatVisibility(true, true);
        }
    }

    private void SetChatVisibility(
        bool visible,
        bool interactive)
    {
        if (chatCanvasGroup == null)
            return;

        if (!visible)
        {
            chatCanvasGroup.alpha = 0f;
        }
        else
        {
            chatCanvasGroup.alpha = interactive
                ? 1f
                : notificationOpacity;
        }

        chatCanvasGroup.interactable =
            visible && interactive;

        chatCanvasGroup.blocksRaycasts =
            visible && interactive;
    }

    private void ShowTemporaryChat()
    {
        if (!hideWhenNotTyping)
            return;

        if (isChatOpen || HasMatchEnded)
            return;

        StopHideTimer();

        // Visible but not interactive.
        // Players retain movement and shooting controls.
        SetChatVisibility(true, false);

        ScrollToBottom();

        hideChatCoroutine =
            StartCoroutine(HideChatAfterDelay());
    }

    private IEnumerator HideChatAfterDelay()
    {
        yield return new WaitForSecondsRealtime(
            messageDisplayDuration
        );

        if (!isChatOpen)
        {
            SetChatVisibility(false, false);
        }

        hideChatCoroutine = null;
    }

    private void StopHideTimer()
    {
        if (hideChatCoroutine != null)
        {
            StopCoroutine(hideChatCoroutine);
            hideChatCoroutine = null;
        }
    }

    private void OnInputSubmitted(string message)
    {
        if (chatInputField.wasCanceled)
            return;

        SubmitChatMessage();
    }

    public void SubmitChatMessage()
    {
        if (!PhotonNetwork.InRoom)
            return;

        if (hideWhenNotTyping && HasMatchEnded)
            return;

        string message = chatInputField.text.Trim();

        if (string.IsNullOrWhiteSpace(message))
        {
            if (hideWhenNotTyping)
            {
                CloseChat();
            }

            return;
        }

        if (message.Length > maxMessageLength)
        {
            message = message.Substring(
                0,
                maxMessageLength
            );
        }

        bool isTeamMessage =
            chatChannelDropdown.value == 1;

        RaiseEventOptions eventOptions =
            new RaiseEventOptions
            {
                Receivers = ReceiverGroup.All
            };

        if (isTeamMessage)
        {
            int localTeam =
                TeamManager.GetTeam(
                    PhotonNetwork.LocalPlayer
                );

            if (localTeam == TeamManager.NoTeam)
            {
                AddSystemMessage(
                    "You have not been assigned a team."
                );

                return;
            }

            List<int> targetActors = new List<int>();

            foreach (Player player in PhotonNetwork.PlayerList)
            {
                if (TeamManager.GetTeam(player) == localTeam)
                {
                    targetActors.Add(player.ActorNumber);
                }
            }

            eventOptions = new RaiseEventOptions
            {
                TargetActors = targetActors.ToArray()
            };
        }

        object[] eventData =
        {
            message,
            isTeamMessage
        };

        bool messageSent = PhotonNetwork.RaiseEvent(
            ChatEventCode,
            eventData,
            eventOptions,
            SendOptions.SendReliable
        );

        if (!messageSent)
        {
            AddSystemMessage(
                "Message could not be sent."
            );

            return;
        }

        // Immediately restore gameplay controls.
        CloseChat();

        // The incoming Photon event will briefly
        // display the sent message for the sender too.
    }

    public void OnEvent(EventData photonEvent)
    {
        if (photonEvent.Code != ChatEventCode)
            return;

        if (!PhotonNetwork.InRoom)
            return;

        if (!(photonEvent.CustomData is object[] data))
            return;

        if (data.Length != 2)
            return;

        if (!(data[0] is string message) ||
            !(data[1] is bool isTeamMessage))
        {
            return;
        }

        Player sender = PhotonNetwork.CurrentRoom.GetPlayer(
            photonEvent.Sender
        );

        if (sender == null)
            return;

        int senderTeam = TeamManager.GetTeam(sender);

        if (isTeamMessage)
        {
            int localTeam =
                TeamManager.GetTeam(
                    PhotonNetwork.LocalPlayer
                );

            if (senderTeam != localTeam ||
                localTeam == TeamManager.NoTeam)
            {
                return;
            }
        }

        if (message.Length > maxMessageLength)
        {
            message = message.Substring(
                0,
                maxMessageLength
            );
        }

        DisplayMessage(
            sender.NickName,
            senderTeam,
            message,
            isTeamMessage
        );

        // Briefly display incoming messages
        // without focusing the input field.
        ShowTemporaryChat();
    }

    private void DisplayMessage(
        string playerName,
        int team,
        string message,
        bool isTeamMessage)
    {
        string teamColor = GetTeamColorHex(team);

        string channel =
            isTeamMessage ? "[TEAM]" : "[ALL]";

        string channelColor =
            isTeamMessage ? teamColor : "#9CA3AF";

        string formattedMessage =
            $"<color={channelColor}>{channel}</color> " +
            $"<color={teamColor}><b>" +
            $"{SanitizeText(playerName)}:</b></color> " +
            $"{SanitizeText(message)}";

        AddMessage(formattedMessage);
    }

    private string GetTeamColorHex(int team)
    {
        if (team == TeamManager.RedTeam)
            return "#FF8585";

        if (team == TeamManager.BlueTeam)
            return "#85B8FF";

        return "#FFFFFF";
    }

    private string SanitizeText(string value)
    {
        if (string.IsNullOrEmpty(value))
            return "";

        return value
            .Replace("<", "＜")
            .Replace(">", "＞")
            .Replace("\n", " ")
            .Replace("\r", " ");
    }

    public void AddSystemMessage(string message)
    {
        AddMessage(
            "<color=#9CA3AF>System: " +
            SanitizeText(message) +
            "</color>"
        );
    }

    private void AddMessage(string message)
    {
        messages.Add(message);

        while (messages.Count > Mathf.Max(1, maxMessages))
        {
            messages.RemoveAt(0);
        }

        chatMessagesText.text =
            string.Join("\n", messages);

        if (!hideWhenNotTyping || isChatOpen)
        {
            ScrollToBottom();
        }
    }

    private void ScrollToBottom()
    {
        if (scrollCoroutine != null)
        {
            StopCoroutine(scrollCoroutine);
        }

        scrollCoroutine =
            StartCoroutine(ScrollToBottomRoutine());
    }

    private IEnumerator ScrollToBottomRoutine()
    {
        yield return null;

        Canvas.ForceUpdateCanvases();

        chatScrollView.verticalNormalizedPosition = 0f;

        scrollCoroutine = null;
    }
}
