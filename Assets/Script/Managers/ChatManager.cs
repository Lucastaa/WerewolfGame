using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Fusion;

public class ChatManager : NetworkBehaviour
{
    public TMP_InputField chatInput;
    public Button sendButton;
    public Transform messageContainer;
    public GameObject messagePrefab;
    public ScrollRect scrollRect;

    public override void Spawned() 
    {
        // Tại đây Runner chắc chắn không null
        Debug.Log("Runner đã sẵn sàng, ID người chơi: " + Runner.LocalPlayer);
    
        // Chỉ đăng ký nút bấm khi đã có mạng
        sendButton.onClick.AddListener(OnSend);
    }

    public void OnSend()   
    {
        // 1. Kiểm tra Runner có tồn tại không
        if (Runner == null || !Runner.IsRunning) 
        {
            Debug.LogError("Runner chưa sẵn sàng! Không thể gửi chat.");
            return;
        }

        // Ban đêm và người đã chết không được chat
        if (GameManager.Instance != null && !GameManager.Instance.CanLocalPlayerChat) return;

        if (!string.IsNullOrEmpty(chatInput.text))
        {
            // 2. Lấy Nickname (Nếu bạn đã lưu vào NetworkHandler hoặc Runner)
            string senderName = LoginManager.LocalPlayerName;
        
            if (string.IsNullOrEmpty(senderName)) senderName = "Annornimous";
            
            RpcSendMessage(senderName + ": " + chatInput.text);
            chatInput.text = "";
        }
    }
    [Rpc(RpcSources.All, RpcTargets.All)] 
    public void RpcSendMessage(string message)
        {
            ReceiveMessage(message);
        } 
    public void ReceiveMessage(string message)
    {
        GameObject msgObj = Instantiate(messagePrefab, messageContainer);
        msgObj.GetComponent<TextMeshProUGUI>().text = message;

        Canvas.ForceUpdateCanvases();
        scrollRect.verticalNormalizedPosition = 0;
    }
}
