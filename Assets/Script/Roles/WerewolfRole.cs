// using Photon.Pun;
// using Photon.Realtime;

// public class WerewolfRole : BaseRole
// {
//     public WerewolfRole(Player player) : base(player)
//     {
//         RoleType = Role.Werewolf;
//         RoleName = "Ma Sói";
//         Description = "Ban đêm chọn một người để giết.";
//     }
//
//     public override void OnNightAction()
//     {
//         if (PhotonNetwork.LocalPlayer.ActorNumber == OwnerPlayer.ActorNumber)
//         {
//             //UIWolfNightVote.Instance.Open(); // Gọi mở UI vote sói
//         }
//     }
// }
