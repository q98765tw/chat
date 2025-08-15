---
title: gesprach文檔

---

## 建立連接

需要先調用 `getWebSocketToken` api 取得 websocket token (簡稱token)

ws url: 

```
ws(wss)://{DomainName}/ws
```

需在 header 或 querystring 帶入 token, 例如:

```
ws://localhost/ws?token=123456
```

## WebSocket 訊息類型
```json
Type: WebSocketMessageType

心跳包:Type = 0,

心跳回應包:Type = 1, 

搜尋帳號:Type = 2,

發出好友邀請:Type = 3,

接受好友邀請:Type = 4,

拒絕好友邀請:Type = 5,

移除好友:Type = 6,
    
添加黑名單:Type = 7,
    
移除黑名單:Type = 8,

同步通訊錄:Type = 9,
    
同步聊天歷史紀錄:Type = 10,

發送聊天訊息:Type = 11,

發送聊天檔案訊息:Type = 12,

已讀錨點:Type = 13,

列表最新聊天訊息:Type = 14,

新好友邀請:Type = 101,
    
好友邀請同意:Type = 102,

好友個人資訊更新:Type = 103
```

## 關於websocketID

```json
websocketID 我現在如果是app發過來的request 吐回去的websocketID 會跟你給的一樣
如果是單純server to client  websocketID 我現在是亂帶(可以再討論)
```

## 連接測試

可推送以下類型的訊息, Server端接收後會馬上推送相關回應

### [0] Ping

發送內容範例
```json
{
  "type": 0,
  "webSocketId": "abc123"
}
```


### [1] Pong

Ping Pong 測試返回

```json
{
  "type": 1,
  "webSocketId": "abc123"
}
```


### [2] Search_Account

搜尋帳號  
account: 帳號  
phone: 手機號碼  


```json
{
  "type": 2,
  "webSocketId": "search123",
  "payload": {
    "account": "user1",
    "phone": "0912345678"
  }
}
```

回覆

```json
{
    "WebSocketId": "search123",
    "Type": 2,
    "Success": true,
    "Data": {
        "data": {
            "UserId": 2,
            "Avatar": "SampleAvatar.png",
            "NickName": "測試User帳號2",
            "Account": "user2",
            "InviteFriendType": 2
        },
        "code": 1,
        "msg": null
    },
    "Error": null
}
```
userId: 用戶ID  
avatar: 用戶頭像  
nickName: 用戶暱稱  
account: 用戶帳號  
inviteFriendType: 邀請好友類型 (0: 等待中 1: 已接受, 2: 已拒絕、尚未發送請求)  



### [3] Invite_friend_sent

發出好友邀請  
receiverId: 接收者ID  

```json
{
  "type": 3,
  "webSocketId": "invite1",
  "payload": {
    "receiverId": 2002
  }
}
```

回覆

```json
{
    "WebSocketId": "invite1",
    "Type": 3,
    "Success": true,
    "Data": {
        "code": 1,
        "msg": null
    },
    "Error": null
}
```



### [4] Invite_friend_accepted

接受好友邀請  
SenderUserId: 發送者ID  

```json
{
  "type": 4,
  "webSocketId": "accept1",
  "payload": {
    "SenderUserId": 2002
  }
}
```

回覆

```json
{
    "WebSocketId": "accept1",
    "Type": 4,
    "Success": true,
    "Data": {
        "code": 1,
        "msg": null
    },
    "Error": null
}
```



### [5] Invite_friend_rejected

拒絕好友邀請  
SenderUserId: 發送者ID  

```json
{
  "type": 5,
  "webSocketId": "reject1",
  "payload": {
    "SenderUserId": 2002
  }
}
```

回覆

```json
{
    "WebSocketId": "reject1",
    "Type": 5,
    "Success": true,
    "Data": {
        "code": 1,
        "msg": null
    },
    "Error": null
}
```



### [6] Friend_removed

移除好友  
userIdB: 被移除的好友ID  

```json
{
  "type": 6,
  "webSocketId": "remove1",
  "payload": {
    "userIdB": 2002
  }
}
```

回覆

```json
{
    "WebSocketId": "remove1",
    "Type": 6,
    "Success": true,
    "Data": {
        "code": 1,
        "msg": null
    },
    "Error": null
}
```


### [7] Blacklist_added

添加黑名單  
blackUserId: 被加入黑名單的用戶ID  

```json
{
  "type": 7,
  "webSocketId": "black1",
  "payload": {
    "blackUserId": 2
  }
}
```

回覆
```json
{
    "WebSocketId": "black1",
    "Type": 7,
    "Success": true,
    "Data": {
        "code": 1,
        "msg": null
    },
    "Error": null
}
```



### [8] Blacklist_removed

移除黑名單(可批量)  
blackUserId: 被移除黑名單的用戶ID  

```json
{
  "type": 8,
  "webSocketId": "black2",
  "payload": {
    "blackUserId": [2,3]
  }
}
```

回覆
```json
{
    "WebSocketId": "black2",
    "Type": 8,
    "Success": true,
    "Data": {
        "code": 1,
        "msg": null
    },
    "Error": null
}
```


### [9] SyncConactHistory

同步通訊錄  
historyId: 通訊錄歷史紀錄ID  

```json
{
  "type": 9,
  "webSocketId": "sync1",
  "payload": {
    "historyId": 0
  }
}
```

回覆
```json
{
    "WebSocketId": "sync1",
    "Type": 9,
    "Success": true,
    "Data": {
        "data": [
            {
                "HistoryId": 1,
                "UserId": 1,
                "TargetUserId": 2,
                "Action": 0
            },
            {
                "HistoryId": 2,
                "UserId": 2,
                "TargetUserId": 1,
                "Action": 1
            }
        ],
        "code": 1,
        "msg": null
    },
    "Error": null
}
```
HistoryId: 通訊錄歷史紀錄ID  
UserId: 用戶ID  
TargetUserId: 目標用戶ID  
Action: 操作類型 (0: 發出好友邀請, 1: 接受好友邀請, 2: 拒絕好友邀請, 3: 添加好友, 4: 移除好友, 5: 添加黑名單, 6: 移除黑名單)  



### [10] SyncMessageHistory

同步聊天歷史紀錄

```json
{
  "type": 10,
  "payload": {
    "historyId": 8
  }
}

```

回覆
```json
{
    "WebSocketId": null,
    "Type": 10,
    "Success": true,
    "Data": {
        "data": [
        {
                "HistoryId": 2,
                "UserId": 3,
                "RoomId": 2,
                "BundleMessageid": null,
                "MessageId": null,
                "Create": "2025-08-11T08:20:48.863Z",
                "Action": 4,
                "Content": "",
                "Files": []
            },
            {
                "HistoryId": 3,
                "UserId": 1,
                "RoomId": 2,
                "BundleMessageid": null,
                "MessageId": null,
                "Create": "2025-08-11T08:20:48.863Z",
                "Action": 4,
                "Content": "",
                "Files": []
            },
            {
                "HistoryId": 9,
                "UserId": 2,
                "RoomId": 1,
                "BundleMessageid": 3,
                "MessageId": 9,
                "Create": "2025-08-08T06:04:43.528Z",
                "Action": 0,
                "Content": "嘻嘻",
                "Files": [
                    {
                        "ChatfileId": 5,
                        "FileName": "S__349118488.jpg",
                        "FileUrl": "/uploads/chatfiles/74dabca6-aa89-4742-858b-9bca389c5551_S__349118488.jpg"
                    },
                    {
                        "ChatfileId": 6,
                        "FileName": "ScreenShot_1708576549.png",
                        "FileUrl": "/uploads/chatfiles/fe35739c-49f8-4619-bc9b-20b324b3ebba_ScreenShot_1708576549.png"
                    }
                ]
            },
            {
                "HistoryId": 11,
                "UserId": 1,
                "RoomId": 1,
                "BundleMessageid": null,
                "MessageId": 11,
                "Create": "2025-08-08T06:05:30.904Z",
                "Action": 0,
                "Content": "該睡覺了",
                "Files": []
            }
        ],
        "code": 1,
        "msg": null
    },
    "Error": null
}
```
HistoryId: 聊天歷史紀錄ID  
UserId: 用戶ID  
RoomId: 聊天室ID  
BundleMessageid: 訊息包ID (如果有的話)  
MessageId: 訊息ID  
ChatfileId: 聊天檔案ID (如果有的話)  
FileName: 檔案名稱 (如果有的話)  
FileUrl: 檔案URL (如果有的話)  
Create: 創建時間  
Action: 操作類型 (0: 發送訊息, 1: 撤回訊息, 2: 刪除訊息, 3: 已讀, 4: 建立房間)  
Content: 訊息內容  


### [11] Message_Added_Text

發送聊天訊息

```json
{
  "type": 11,
  "payload": {
    "roomId": 123,
    "content": "嗨!你好"
  }
}
```

回覆
```json
{
    "WebSocketId": null,
    "Type": 11,
    "Success": true,
    "Data": {
        "code": 1,
        "msg": null
    },
    "Error": null
}
```

收到的人
```json
{
    "WebSocketId": "sync-message-history",
    "Type": 10,
    "Success": true,
    "Data": {
        "RoomId": 1,
        "UserId": 1,
        "HistoryId": 9,
        "MessageType": "message",
        "BundleMessageId": null,
        "Message": "嗨!你好",
        "Create": "2025-08-13T08:05:49.575Z",
        "Files": []
    },
    "Error": null
}
```
message: 訊息內容


### [12] Message_Added_File

發送聊天檔案訊息  

發送用api

收到的人
```json
{
    "WebSocketId": "sync-message-history",
    "Type": 10,
    "Success": true,
    "Data": {
        "RoomId": 1,
        "UserId": 2,
        "HistoryId": 10,
        "MessageType": "message",
        "BundleMessageId": 2,
        "Message": "你看",
        "Create": "2025-08-13T08:06:50.677Z",
        "Files": [
            {
                "MessageId": 8,
                "FileName": "740743997.624253.mp4",
                "FileUrl": "/uploads/chatfiles/4084a138-4a1e-48f4-8bb1-ef543b30de25_740743997.624253.mp4",
                "Type": 1
            },
            {
                "MessageId": 9,
                "FileName": "1668165106671.gif",
                "FileUrl": "/uploads/chatfiles/8eb07131-1708-4faf-a238-d9ff394278ea_1668165106671.gif",
                "Type": 1
            }
        ]
    },
    "Error": null
}
```
roomId: 聊天室ID  
bundleMessageId: 訊息包ID (如果有的話)  
message: 訊息內容 (如果有的話)  
files: 檔案列表  
messageId: 訊息ID  
fileName: 檔案名稱  
fileUrl: 檔案URL  
type: 檔案類型 (0: 文字, 1: 檔案(照片、影片))  


### [13] Message_Reed_Anchor

已讀錨點

```json
{
  "Type": 13,
  "Payload": {
    "roomId": 1,
    "messageId": 2
  }
}
```

回覆
```json
{
    "WebSocketId": null,
    "Type": 13,
    "Success": true,
    "Data": {
        "code": 1,
        "msg": null
    },
    "Error": null
}
```

收到的人
```json
{
    "WebSocketId": "sync-message-history",
    "Type": 10,
    "Success": true,
    "Data": {
        "RoomId": 1,
        "HistoryId": 12,
        "MessageType": "anchor",
        "UserId": 1,
        "MessageAnchorId": 8
    },
    "Error": null
}
```
RoomId: 聊天室ID
UserId: 用戶ID
MessageAnchorId: 訊息錨點ID  


### [14] Message_Last_Chat
列表最新聊天訊息
```json
{
  "Type": 14,
  "Payload": {
    "roomId": 1
  }
}
```

回覆
```json
{
    "WebSocketId": null,
    "Type": 14,
    "Success": true,
    "Data": {
        "data": [
            {
                "RoomId": 2,
                "HistoryId": 20,
                "MessageId": 17,
                "UserId": 1,
                "Content": "哇哇",
                "Files": [
                    {
                        "ChatfileId": 10,
                        "FileName": "1668165106671.gif",
                        "FileUrl": "/uploads/chatfiles/3d0e345f-cb9a-4dc5-bb71-e00846f5ce1e_1668165106671.gif"
                    },
                    {
                        "ChatfileId": 11,
                        "FileName": "20220712192715_614ec.jpeg",
                        "FileUrl": "/uploads/chatfiles/69ce56b0-a38c-4e79-921e-b5eb71da12fd_20220712192715_614ec.jpeg"
                    }
                ],
                "Create": "2025-08-15T06:53:10.214Z"
            },
            {
                "RoomId": 1,
                "HistoryId": 18,
                "MessageId": 15,
                "UserId": 2,
                "Content": "好的",
                "Files": [],
                "Create": "2025-08-14T06:58:52.68Z"
            }
        ],
        "code": 1,
        "msg": null
    },
    "Error": null
}
```


### [101] 收到好友邀請

```json
{
    "WebSocketId": "4809ca95-e517-4f1d-949b-901dc6f60469",
    "Type": 101,
    "Success": true,
    "Data": {
        "ReceiverId": 2,
        "InviterId": 1,
        "InviterName": "測試User帳號"
    },
    "Error": null
}
```
ReceiverId: 接收者ID  
InviterId: 發送者ID  
InviterName: 發送者名稱  


### [102] 好友邀請被接受

接受人:
```json
{
    "WebSocketId": "73fcc3bb-a5dc-4627-bf9c-6d87e799ad8b",
    "Type": 102,
    "Success": true,
    "Data": {
        "ReceiverId": 3,
        "AccepterId": 2,
        "AccepterName": "測試User帳號2",
        "RoomId": 3,
        "HistoryId": 13
    },
    "Error": null
}
```

被接受人:
```json
{
    "WebSocketId": "6ea94e75-5f62-40fb-9a83-4b8ff51747c6",
    "Type": 102,
    "Success": true,
    "Data": {
        "ReceiverId": 2,
        "AccepterId": 3,
        "AccepterName": "西西",
        "RoomId": 3,
        "HistoryId": 14
    },
    "Error": null
}
```
ReceiverId: 接收者ID  
AccepterId: 接受者ID  
AccepterName: 接受者名稱  


### [103] 好友個人資訊更新
```json
{
    "WebSocketId": "friend-info-updated",
    "Type": 103,
    "Success": true,
    "Data": {
        "userId": 1,
        "avatar": "32938d30-d57e-4c81-a022-2ff1610cd41d.jpeg",
        "nickname": "小皮球",
        "updateTime": "2025-08-11T03:12:19.959Z"
    },
    "Error": null
}
```
userId: 用戶ID  
avatar: 用戶頭像  
nickname: 用戶暱稱  
updateTime: 更新時間  