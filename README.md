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

**Chơi thử một mình:** chủ phòng bấm **+ Bot** ít nhất 4 lần (9 lần để có đủ mọi vai) rồi bấm **Start**. Nút này chỉ hiện trong Unity Editor hoặc bản Development Build.

**Chơi nhiều người:** mọi người cùng bấm **Tìm phòng**. Hiện tất cả đều vào chung một phòng.

## Cách chơi

Luật dựa theo board game Ultimate Werewolf. Một ván có từ 5 đến 12 người, tính cả bot. Phòng mạng hiện nhận tối đa 10 người thật (`PlayerCount` trong `NetworkProjectConfig.fusion`).

| Vai | Có từ | Khả năng |
| --- | --- | --- |
| Ma sói | 5 người | Đêm đầu chỉ nhận mặt nhau. Từ đêm 2, cả bầy phải chọn cùng một người thì mới cắn được. |
| Tiên tri | 5 người | Mỗi đêm biết một người có phải Sói không. |
| Bán sói | 5 người | Thuộc phe dân làng, nhưng bị Sói cắn thì hóa Sói. |
| Phù thủy | 6 người | Có 1 thuốc cứu và 1 thuốc độc cho cả ván, được dùng cả hai trong một đêm, kể cả đêm đầu. |
| Thằng ngố | 6 người | Thắng riêng nếu bị treo cổ, ván vẫn tiếp tục. |
| Bác sĩ | 8 người | Từ đêm 2, mỗi đêm che chở một người khác khỏi bị Sói cắn, không chọn một người hai đêm liền. |
| Sói đầu đàn | 9 người | Một lần mỗi ván, vào đêm ngay sau khi có Sói bị treo cổ, được biến con mồi thành Sói. |
| Thầy bói | 9 người | Mỗi đêm biết một người có vai đặc biệt không, tức là khác Dân làng và Ma sói thường. |
| Thám tử | 10 người | Một lần mỗi ván, biết trong nhóm gồm một người và hai người còn sống ngồi cạnh có Sói không. |
| Dân làng | 5 người | Nhận các chỗ còn lại. Không có khả năng đặc biệt, tìm Sói bằng thảo luận và vote. |

Số Sói, tính cả Sói đầu đàn: 1 khi có 5–8 người, 2 khi có 9–11 người, 3 khi có 12 người. Các vai đặc biệt khác có một người mỗi vai.

Sau khi chia bài, mọi người có 8 giây để xem vai. Ván chơi sau đó lặp lại các lượt sau:

1. **Đêm (30 giây):** Sói chọn con mồi, các vai có khả năng ban đêm hành động.
2. **Lượt Phù thủy (15 giây):** cứu người bị cắn, đầu độc một người, hoặc bấm **Xong**. Lượt này chỉ có khi ván có Phù thủy.
3. **Ban ngày (30 giây):** công bố người chết và thảo luận.
4. **Vote (20 giây):** chọn người để treo cổ hoặc bỏ phiếu trắng.

Lượt kết thúc sớm khi mọi người cần hành động đã chọn xong. Riêng ban đêm từ đêm 2, nếu bầy Sói chưa thống nhất thì game chờ tới hết giờ.

**Điều kiện thắng**

- **Dân làng** thắng khi không còn Sói nào sống.
- **Sói** thắng khi số Sói còn sống bằng hoặc nhiều hơn số người còn lại.
- **Thằng ngố** thắng riêng khi bị treo cổ.

**Luật khác**

- Bầy Sói không thống nhất thì đêm đó không ai bị cắn.
- Chỉ treo cổ khi hơn một nửa số người còn sống cùng chọn một người.
- Người chết được lật vai.
- Trong ván, không ai chat được vào ban đêm, và người đã chết không chat được nữa.
- Thoát giữa ván được tính là đã chết.

Mục **Thẻ** ở menu chính có 11 thẻ bài. Ván chơi dùng 10 thẻ, chỉ chưa có Quản ngục.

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
- [ ] Đưa Quản ngục vào ván chơi
- [ ] Chơi trên web, vào phòng bằng mã QR
