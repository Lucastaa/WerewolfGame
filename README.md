# Werewolf (Ma Sói)

<img src="Assets/Canva/MainScene.png" alt="Hình nền ngôi làng của game" width="240" align="right">

Game Ma Sói nhiều người chơi qua mạng, màn hình dọc, giao diện tiếng Việt. Game làm bằng Unity 6 và Photon Fusion 2.

Mỗi người nhận một vai bí mật. Ban đêm Sói chọn người để cắn, ban ngày cả làng thảo luận rồi vote treo cổ người bị nghi là Sói.

> [!IMPORTANT]
> Vòng chơi đầy đủ (chia bài, đêm, vote, báo phe thắng) đang nằm ở [PR #1](https://github.com/Lucastaa/WerewolfGame/pull/1), nhánh `claude/project-thread-rep0mr`, và chưa được chạy thử trong Unity. Nhánh `main` hiện mới có nhập tên, menu, xem thẻ bài, vào phòng và chat. Phần [Cách chơi](#cách-chơi) bên dưới mô tả bản trong PR #1.

## Chạy game

Cần có [Unity Hub](https://unity.com/download), Unity Editor **6000.1.7f1** và kết nối mạng.

1. Tải mã nguồn:

   ```bash
   git clone https://github.com/Lucastaa/WerewolfGame.git
   cd WerewolfGame
   ```

2. Để thử vòng chơi đầy đủ khi PR #1 chưa merge, chuyển sang nhánh của PR:

   ```bash
   git checkout claude/project-thread-rep0mr
   ```

3. Trong Unity Hub, chọn **Add project from disk**, trỏ tới thư mục `WerewolfGame` rồi mở bằng đúng phiên bản trên.
4. Mở `Assets/Scenes/LoginScene.unity` và bấm **Play**. Hãy luôn bắt đầu từ scene này, vì tên người chơi và kết nối mạng được tạo trước khi vào màn chơi.
5. Nhập tên, bấm **Login**, rồi bấm **Tìm phòng**.

**Chơi thử một mình:** chủ phòng bấm **+ Bot** ít nhất 3 lần rồi bấm **Start**. Nút này chỉ hiện trong Unity Editor hoặc bản Development Build.

**Chơi nhiều người:** mọi người cùng bấm **Tìm phòng**. Hiện tất cả đều vào chung một phòng.

## Cách chơi

Một ván có từ 4 đến 12 người, tính cả bot. Phòng mạng hiện nhận tối đa 10 người thật (`PlayerCount` trong `NetworkProjectConfig.fusion`).

| Vai | Số lượng | Khả năng |
| --- | --- | --- |
| Ma sói | 1 (4–6 người), 2 (7–10 người), 3 (11–12 người) | Mỗi đêm cùng bầy chọn một người để cắn. |
| Tiên tri | 1 | Mỗi đêm soi vai của một người. |
| Phù thủy | 1 | Có 1 thuốc cứu và 1 thuốc độc. Mỗi đêm dùng tối đa một loại, không dùng thuốc độc đêm đầu. |
| Dân làng | Số người còn lại | Không có khả năng đặc biệt, tìm Sói bằng thảo luận và vote. |

Sau khi chia bài, mọi người có 8 giây để xem vai. Ván chơi sau đó lặp lại các lượt sau:

1. **Đêm (30 giây):** Sói chọn con mồi, Tiên tri soi vai.
2. **Lượt Phù thủy (15 giây):** cứu người bị cắn, đầu độc một người hoặc bỏ qua.
3. **Ban ngày (30 giây):** công bố người chết và thảo luận.
4. **Vote (20 giây):** chọn người để treo cổ hoặc bỏ phiếu trắng.

Lượt kết thúc sớm khi mọi người cần hành động đã chọn xong.

**Điều kiện thắng**

- **Dân làng** thắng khi không còn Sói nào sống.
- **Sói** thắng khi số Sói còn sống bằng hoặc nhiều hơn số người còn lại.

**Luật khác**

- Sói hòa phiếu thì chọn ngẫu nhiên trong những người nhiều phiếu nhất.
- Ban ngày hòa phiếu thì không ai bị treo cổ.
- Trong ván, không ai chat được vào ban đêm, và người đã chết không chat được nữa.
- Thoát giữa ván được tính là đã chết.

Mục **Thẻ** ở menu chính có 11 thẻ bài, nhưng ván chơi hiện chỉ dùng 4 vai ở bảng trên.

## Công nghệ

| Thành phần | Dùng cho |
| --- | --- |
| Unity 6000.1.7f1, URP 2D | Nền tảng game |
| Photon Fusion 2.0.12 (Shared Mode) | Phòng chơi, đồng bộ ván và chat |
| Firebase 12.10.0 | Mới có mã thử ghi Realtime Database, chưa phục vụ vòng chơi |
| TextMesh Pro | Hiển thị chữ tiếng Việt |
| [Simple Scroll-Snap](Assets/Simple%20Scroll-Snap) | Cuộn xem thẻ bài |

Photon và Firebase đã kèm sẵn trong repo. Nếu bạn fork để làm game riêng, hãy thay bằng cấu hình của mình:

- **Photon:** tạo app loại Fusion trên [Photon Dashboard](https://dashboard.photonengine.com), rồi điền App ID vào `Assets/Photon/Fusion/Resources/PhotonAppSettings.asset`.
- **Firebase:** thay `Assets/google-services.json` và địa chỉ database trong `Assets/Script/Not Working/FirebaseObj.cs`.

## Cấu trúc dự án

```text
Assets/
├── Scenes/                 Các màn hình của game
├── Script/
│   ├── Managers/           Đăng nhập, kết nối mạng, chat
│   ├── 4 hour working/     GameManager, PlayerInfo và vòng chơi
│   ├── Core/, Roles/       Luật chơi và các vai
│   ├── UI/                 Giao diện ván chơi, thẻ bài
│   └── Not Working/        Mã thử nghiệm, một phần vẫn gắn trong scene
├── Cards/, Canva/          Hình thẻ bài và hình nền
├── Prefab/                 Prefab người chơi và các thành phần khác
├── Music/, Font/           Nhạc, âm thanh và font chữ
└── Photon/, Firebase/      SDK của bên thứ ba
```

Các scene chạy theo thứ tự `LoginScene` → `MainMenuScene` → `GameScene`. `LobbyScene` và `FinalScene` chưa được dùng.

`NetworkHandler.cs` mở `GameScene` theo số thứ tự 3 trong Build Settings. Nếu đổi thứ tự scene, hãy sửa cả số này.

## Việc còn lại

- [ ] Chạy thử vòng chơi đầy đủ trong Unity và với nhiều máy
- [ ] Tạo phòng riêng và chọn phòng
- [ ] Thay giao diện ván chơi tạm bằng thiết kế chính thức
- [ ] Đưa các vai khác trong bộ thẻ vào ván chơi
- [ ] Chơi trên web, vào phòng bằng mã QR
