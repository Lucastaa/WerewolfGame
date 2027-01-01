// using Photon.Realtime;
//
// public abstract class BaseRole
// {
//     public Role RoleType;
//     public string RoleName;
//     public string Description;
//
//     public bool IsAlive = true;
//     public Player OwnerPlayer;
//
//     public BaseRole(Player player)
//     {
//         OwnerPlayer = player;
//     }
//
//     // Hàm được gọi ban đêm nếu có hành động
//     public virtual void OnNightAction() { }
//
//     // Hàm được gọi ban ngày nếu có quyền vote đặc biệt
//     public virtual void OnDayAction() { }
//
//     // Hàm khi chết
//     public virtual void OnDeath() { }
// }
