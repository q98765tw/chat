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

釘選聊天室:Type = 15,

單一聊天室歷史紀錄:Type = 16,

設定聊天置頂:Type = 17,

取得聊天室狀態:Type = 18,

新好友邀請:Type = 101,
    
好友邀請同意:Type = 102,

好友個人資訊更新:Type = 103,

/更新未讀訊息數量:Type = 104,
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
    "account": "user2",
    "phone": ""
  }
}
```

回覆

```json
{
    "webSocketId": "search123",
    "type": 2,
    "success": true,
    "data": {
        "data": {
            "userId": 2,
            "avatar": "SampleAvatar.png",
            "nickName": "測試User帳號2",
            "account": "user2",
            "inviteFriendType": 1
        },
        "code": 1,
        "msg": null
    },
    "error": null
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

通知自己

```json
{
    "webSocketId": "Invite_friend_sent",
    "type": 3,
    "success": true,
    "data": {
        "userId": 2,
        "message": "已發送好友邀請"
    },
    "error": null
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
    "senderUserId": 1
  }
}
```

回覆

```json
{
    "webSocketId": "accept1",
    "type": 4,
    "success": true,
    "data": {
        "code": 1,
        "msg": null
    },
    "error": null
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
    "senderUserId": 2002
  }
}
```

回覆

```json
{
    "webSocketId": "reject1",
    "type": 5,
    "success": true,
    "data": {
        "code": 1,
        "msg": null
    },
    "error": null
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
    "userIdB": 2
  }
}
```

回覆(ws給自己多裝置)

```json
{
    "webSocketId": "friend_removed",
    "type": 6,
    "success": true,
    "data": {
        "userId": 2,
        "message": "好友已移除"
    },
    "error": null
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

回覆(ws給自己多裝置)
```json
{
    "webSocketId": "blacklist_added",
    "type": 7,
    "success": true,
    "data": {
        "blackUserId": 2,
        "message": "已加入黑名單"
    },
    "error": null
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

回覆(ws給自己多裝置)
```json
{
    "webSocketId": "blacklist_removed",
    "type": 8,
    "success": true,
    "data": {
        "blackUserId": 2,
        "message": "已移除黑名單"
    },
    "error": null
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
    "webSocketId": "sync1",
    "type": 9,
    "success": true,
    "data": {
        "data": [
            {
                "historyId": 1,
                "userId": 1,
                "targetUserId": 3,
                "action": 0
            },
            {
                "historyId": 2,
                "userId": 3,
                "targetUserId": 1,
                "action": 1
            },
            {
                "historyId": 5,
                "userId": 1,
                "targetUserId": 2,
                "action": 0
            },
            {
                "historyId": 6,
                "userId": 2,
                "targetUserId": 1,
                "action": 1
            },
            {
                "historyId": 3,
                "userId": 1,
                "targetUserId": null,
                "action": 7
            }
        ],
        "code": 1,
        "msg": null
    },
    "error": null
}
```
HistoryId: 通訊錄歷史紀錄ID  
UserId: 用戶ID  
TargetUserId: 目標用戶ID  
Action: 操作類型 (0: 發出好友邀請, 1: 接受好友邀請, 2: 拒絕好友邀請, 3: 添加好友, 4: 移除好友, 5: 添加黑名單, 6: 移除黑名單, 7: 個人資料更新)  



### [10] SyncMessageHistory

同步聊天歷史紀錄

```json
{
  "webSocketId": "history",
  "type": 10,
  "payload": {
    "historyId": 8
  }
}
```

回覆
```json
{
    "webSocketId": "history",
    "type": 10,
    "success": true,
    "data": {
        "data": [
        {
                "historyId": 2,
                "userId": 3,
                "roomId": 2,
                "bundleMessageid": null,
                "messageId": null,
                "create": "2025-08-11T08:20:48.863Z",
                "action": 4,
                "content": "",
                "files": []
            },
            {
                "historyId": 3,
                "userId": 1,
                "roomId": 2,
                "bundleMessageid": null,
                "messageId": null,
                "create": "2025-08-11T08:20:48.863Z",
                "action": 4,
                "content": "",
                "files": []
            },
            {
                "historyId": 10,
                "userId": 2,
                "roomId": 1,
                "bundleMessageId": null,
                "messageId": 18,
                "create": "2025-08-19T07:02:09.096Z",
                "action": 0,
                "content": "嗨!你好",
                "files": []
            },
            {
                "historyId": 11,
                "userId": 1,
                "roomId": 1,
                "bundleMessageId": 8,
                "messageId": 19,
                "create": "2025-08-19T07:02:54.332Z",
                "action": 0,
                "content": "有順序的",
                "files": [
                    {
                        "chatfileId": 17,
                        "messageId": 19,
                        "fileName": "777268051.284731.mp4",
                        "fileUrl": "/uploads/chatfiles/935a9bff-636e-4aa5-87e7-71244d054dda_777268051.284731.mp4",
                        "order": 1
                    },
                    {
                        "chatfileId": 18,
                        "messageId": 20,
                        "fileName": "20220712192715_614ec.jpeg",
                        "fileUrl": "/uploads/chatfiles/165ddb50-0cc5-4d82-81cd-49760c4fd8d6_20220712192715_614ec.jpeg",
                        "order": 2
                    }
                ]
            },
        ],
        "code": 1,
        "msg": null
    },
    "error": null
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
Action: 操作類型 (0: 發送訊息, 1: 撤回訊息, 2: 刪除訊息, 3: 刪除聊天室訊息, 4: 置頂訊息)  
Content: 訊息內容  


### [11] Message_Added_Text

發送聊天訊息(沒有要回覆replyMessageId不給就好)

```json
{
  "webSocketId": "uid_timeStamp",
  "type": 11,
  "payload": {
    "roomId": 1,
    "content": "吃早餐",
    "replyMessageId": 3
  }
}
```

房間內所有人(包含自己)
```json
{
    "webSocketId": "1_1756457320701",
    "type": 11,
    "success": true,
    "data": {
        "roomId": 1,
        "userId": 1,
        "messageId": 5,
        "bundleMessageId": null,
        "replyMessageId": 3,
        "message": "吃早餐",
        "create": "2025-08-29T08:48:40.701Z",
        "files": []
    },
    "error": null
}
```
roomId: 聊天室ID  
userId: 用戶ID  
messageId: 訊息ID  
bundleMessageId: 訊息包ID (如果有的話)  
message: 訊息內容  

錯誤時
```json
{
    "webSocketId": "uid_timeStamp",
    "type": 0,
    "success": false,
    "data": null,
    "error": "Missing required field: content"
}
```


### [12] Message_Added_File

發送聊天檔案訊息  

發送用api

房間內所有人(包含自己)
```json
{
    "webSocketId": "1_1756458830415",
    "type": 12,
    "success": true,
    "data": {
        "roomId": 1,
        "userId": 1,
        "messageId": null,
        "bundleMessageId": 1,
        "replyMessageId": 3,
        "message": "這個",
        "create": "2025-08-29T09:13:50.415Z",
        "files": [
            {
                "messageId": 7,
                "fileName": "bt1iz42vjmokkskc808kwkco8syjyfc-1000x526.jpg",
                "fileUrl": "/uploads/chatfiles/e616f3e6-69fb-42ad-9fae-49d528fb356e_bt1iz42vjmokkskc808kwkco8syjyfc-1000x526.jpg",
                "order": 1
            },
            {
                "messageId": 8,
                "fileName": "derpy-tiger-derpy.gif",
                "fileUrl": "/uploads/chatfiles/ace251d0-65a0-48e4-b2f2-14530119f498_derpy-tiger-derpy.gif",
                "order": 2
            }
        ]
    },
    "error": null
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
"webSocketId": "message-anchor",
  "type": 13,
  "payload": {
    "roomId": 1,
    "messageId": 2
  }
}
```

房間內所有人(包含自己)
```json
{
    "webSocketId": "message-anchor",
    "type": 13,
    "success": true,
    "data": {
        "roomId": 1,
        "userId": 1,
        "messageAnchorId": 2
    },
    "error": null
}
```
RoomId: 聊天室ID  
historyId: 聊天歷史紀錄ID  
UserId: 用戶ID  
MessageAnchorId: 訊息錨點ID  

錯誤時
```json
{
    "webSocketId": "message-anchor",
    "type": 0,
    "success": false,
    "data": null,
    "error": "Missing required field: messageId"
}
```


### [14] Message_Last_Chat
列表最新聊天訊息
```json
{
  "webSocketId": "last-chat",
  "type": 14,
  "payload": {
  }
}
```

回覆
```json
{
    "webSocketId": "last-chat",
    "type": 14,
    "success": true,
    "data": {
        "data": [
            {
                "roomId": 1,
                "messageId": 9,
                "senderId": 2,
                "unread": 2,
                "create": "2025-08-27T05:41:23.6Z",
                "content": 
                    {
                        "type": "Text",
                        "text": "嗨!你好",
                        "files": []
                    }
            }
        ],
        "code": 1,
        "msg": null
    },
    "error": null
}
```
```json
{
    "webSocketId": "last-chat",
    "type": 14,
    "success": true,
    "data": {
        "data": [
            {
                "roomId": 1,
                "messageId": 10,
                "senderId": 2,
                "unread": 6,
                "create": "2025-08-27T05:46:26.803Z",
                "content": {
                    "type": "image",
                    "text": "這個",
                    "files": [
                        {
                            "chatfileId": 5,
                            "messageId": 10,
                            "fileName": "bt1iz42vjmokkskc808kwkco8syjyfc-1000x526.jpg",
                            "fileUrl": "/uploads/chatfiles/93a940f0-10ba-4ca1-a788-fc52c5175551_bt1iz42vjmokkskc808kwkco8syjyfc-1000x526.jpg",
                            "order": 1
                        }
                    ]
                }
            }
        ],
        "code": 1,
        "msg": null
    },
    "error": null
}
```
RoomId: 聊天室ID   
MessageId: 訊息ID  
senderId: 發送用戶ID  
Content: 訊息內容  
Unread: 未讀訊息數量  
Create: 創建時間   
Content Type: 訊息類型 (Text: 文字, image: 圖片, video: 影片)  
Text: 文字內容  
Files: 檔案列表  
ChatfileId: 聊天檔案ID  
FileName: 檔案名稱  
FileUrl: 檔案URL  
Order: 檔案順序  


### [15] Room_Pin_Updated
聊天室釘選更新
```json
{
  "webSocketId": "top",
  "type": 15,
  "payload": {
    "roomId": 1,
    "isPin":true
  }
}
```

通知自己
```json
{
    "webSocketId": "1_1755847880993",
    "type": 15,
    "success": true,
    "data": {
        "roomId": 1,
        "isPin": true,
        "pinTime": "2025-08-22T07:23:02.304253Z"
    },
    "error": null
}
```
roomId: 聊天室ID  
isPin: 是否釘選 (true: 釘選, false: 取消釘選)  
pinTime: 釘選時間 (如果有的話)


錯誤時
```json
{
    "webSocketId": "top",
    "type": 0,
    "success": false,
    "data": null,
    "error": "Invalid request payload"
}
```


### [16] Single_MessageHistory
單一聊天室歷史紀錄
```json
{
  "webSocketId": "history",
  "type": 16,
  "payload": {
    "roomId":2,
    "historyId": 0
  }
}
```
roomId: 聊天室ID  
historyId: 聊天歷史紀錄ID (從哪一筆開始抓, 0表示從第一筆開始抓)  

回覆
```json
{
    "webSocketId": "history",
    "type": 16,
    "success": true,
    "data": {
        "data": [
            {
                "historyId": 11,
                "userId": 1,
                "roomId": 1,
                "bundleMessageId": null,
                "messageId": null,
                "replyMessageId": null,
                "create": "2025-08-29T07:28:50.897Z",
                "action": 3,
                "content": "",
                "files": []
            },
            {
                "historyId": 12,
                "userId": 1,
                "roomId": 1,
                "bundleMessageId": null,
                "messageId": 4,
                "replyMessageId": 3,
                "create": "2025-08-29T08:45:46.941Z",
                "action": 0,
                "content": "早安",
                "files": []
            },
            {
                "historyId": 13,
                "userId": 1,
                "roomId": 1,
                "bundleMessageId": null,
                "messageId": 5,
                "replyMessageId": 3,
                "create": "2025-08-29T08:48:40.659Z",
                "action": 0,
                "content": "吃早餐",
                "files": []
            },
            {
                "historyId": 14,
                "userId": 1,
                "roomId": 1,
                "bundleMessageId": null,
                "messageId": 6,
                "replyMessageId": null,
                "create": "2025-08-29T08:49:41.232Z",
                "action": 0,
                "content": "出門",
                "files": []
            },
            {
                "historyId": 15,
                "userId": 1,
                "roomId": 1,
                "bundleMessageId": 1,
                "messageId": 7,
                "replyMessageId": 3,
                "create": "2025-08-29T09:13:50.55Z",
                "action": 0,
                "content": "這個",
                "files": [
                    {
                        "chatfileId": 1,
                        "messageId": 7,
                        "fileName": "bt1iz42vjmokkskc808kwkco8syjyfc-1000x526.jpg",
                        "fileUrl": "/uploads/chatfiles/e616f3e6-69fb-42ad-9fae-49d528fb356e_bt1iz42vjmokkskc808kwkco8syjyfc-1000x526.jpg",
                        "order": 1
                    },
                    {
                        "chatfileId": 2,
                        "messageId": 8,
                        "fileName": "derpy-tiger-derpy.gif",
                        "fileUrl": "/uploads/chatfiles/ace251d0-65a0-48e4-b2f2-14530119f498_derpy-tiger-derpy.gif",
                        "order": 2
                    }
                ]
            }
        ],
        "code": 1,
        "msg": null
    },
    "error": null
}
```
HistoryId: 聊天歷史紀錄ID  
UserId: 用戶ID  
RoomId: 聊天室ID  
BundleMessageid: 訊息包ID (如果有的話)(檔案訊息才有)  
MessageId: 訊息ID  
ReplyMessageId: 回覆訊息ID (如果有的話)  
ChatfileId: 聊天檔案ID (如果有的話)(檔案訊息才有)  
FileName: 檔案名稱 (如果有的話)(檔案訊息才有)  
FileUrl: 檔案URL (如果有的話)(檔案訊息才有)  
Create: 創建時間  
Action: 操作類型 (0: 發送訊息, 1: 撤回訊息, 2: 刪除訊息, 3: 刪除聊天室訊息, 4: 置頂訊息)  
Content: 訊息內容  

一綑訊息的資料說明:如果有一次發多張照片的訊息，類似上面的historyId:15這筆資料，外層的messageid會去抓這捆資料的第一筆的messageid，個別照片的messageid會放在files裡面


### [17] Message_Pinned
設定聊天置頂
```json
{
  "webSocketId": "history",
  "type": 17,
  "payload": {
    "roomId":1,
    "messageId": 8,
    "isPinned": true
  }
}
```

房間內所有人(包含自己)
```json
{
    "webSocketId": "pinned_8_1756460769995",
    "type": 17,
    "success": true,
    "data": {
        "roomId": 1,
        "userId": 1,
        "messageId": 8,
        "isPinned": true,
        "type": 1,
        "create": "2025-08-29T09:46:09.995Z"
    },
    "error": null
}
```
roomId: 聊天室ID  
userId: 用戶ID  
messageId: 訊息ID  
isPinned: 是否置頂 (true: 置頂, false: 取消置頂)  
type: 置頂訊息類型 (0: 一般文字, 1: 圖片或照片 2: 影片 3: 一般檔案)  


### [18] SyncChatRoomBaseState
取得聊天室狀態
```json
{
  "webSocketId": "room-state",
  "type": 18,
  "payload": {
  }
}
```

回覆
```json
{
    "webSocketId": "room-state",
    "type": 18,
    "success": true,
    "data": {
        "data": [
            {
                "roomId": 1,
                "type": 0,
                "pinTime": "2025-08-22T07:38:18.739Z",
                "roomName": null,
                "avatarUrl": null,
                "anchorMessageId": null,
                "unread": 1,
                "uid": 2
            },
            {
                "roomId": 33,
                "type": 0,
                "pinTime": null,
                "roomName": null,
                "avatarUrl": null,
                "anchorMessageId": null,
                "unread": 0,
                "uid": 3
            }
        ],
        "code": 1,
        "msg": null
    },
    "error": null
}
```
roomId: 聊天室ID  
type: 聊天室類型 (0: 一對一, 1: 群組)  
isPin: 是否釘選 (true: 釘選, false: 取消釘選)  
roomName: 聊天室名稱 (如果有的話)  
avatarUrl: 聊天室頭像 (如果有的話)  
anchorMessageId: 訊息錨點ID (如果有的話)  
unread: 未讀訊息數量  
uid: 聊天室對方用戶ID (如果是一對一的話)  


### [19] PersonalChatRoomCreate
建立個人聊天室
```json
{
  "webSocketId": "history",
  "type": 19,
  "payload": {
    "otherUserId":1,
  }
}
```

回覆
```json
{
    "webSocketId": "history",
    "type": 19,
    "success": true,
    "data": {
        "data": {
            "roomId": 1
        },
        "code": 1,
        "msg": null
    },
    "error": null
}
```


### [20] Message_Withdrawn
撤回訊息
```json
{
  "webSocketId": "last-chat",
  "type": 20,
  "payload": {
    "messageId":13
  }
}
```

房間內所有人(包含自己)
```json
{
    "webSocketId": "message_withdrawn_13_1756364375078",
    "type": 20,
    "success": true,
    "data": {
        "roomId": 1,
        "messageId": 13,
        "userId": 1,
        "withdrawTime": "2025-08-28T06:59:35.077Z"
    },
    "error": null
}
```


### [21] Message_Deleted
刪除訊息
```json
{
  "webSocketId": "last-chat",
  "type": 21,
  "payload": {
    "messageId":19
  }
}
```

通知自己
```json
{
    "webSocketId": "message_deleted_19_1756370954809",
    "type": 21,
    "success": true,
    "data": {
        "roomId": 1,
        "messageId": 19,
        "deleteTime": "2025-08-28T08:49:14.808Z"
    },
    "error": null
}
```



### [22] DeleteRoomMessages
刪除聊天室訊息
```json
{
  "webSocketId": "delete",
  "type": 22,
  "payload": {
    "roomId":1,
  }
}
```

通知自己
```json
{
    "webSocketId": "delete",
    "type": 22,
    "success": true,
    "data": {
        "roomId": 1,
        "message": "聊天室訊息已刪除"
    },
    "error": null
}
```



### [101] 收到好友邀請

```json
{
    "webSocketId": "c90359e0-5faf-4b76-944e-afdbf11e1f9d",
    "type": 101,
    "success": true,
    "data": {
        "receiverId": 2,
        "inviterId": 1,
        "inviterName": "測試User帳號"
    },
    "error": null
}
```
ReceiverId: 接收者ID  
InviterId: 發送者ID  
InviterName: 發送者名稱  


### [102] 好友邀請被接受

接受人:
```json
{
    "webSocketId": "438a72a7-6d95-45c7-b8a1-904387a9e4e8",
    "type": 102,
    "success": true,
    "data": {
        "receiverId": 1,
        "accepterId": 2,
        "accepterName": "測試User帳號2",
        "roomId": 3
    },
    "error": null
}
```

被接受人:
```json
{
    "webSocketId": "005af329-3099-4120-9bad-77769b81c643",
    "type": 102,
    "success": true,
    "data": {
        "receiverId": 2,
        "accepterId": 1,
        "accepterName": "測試User帳號",
        "roomId": 3
    },
    "error": null
}
```
ReceiverId: 接收者ID  
AccepterId: 接受者ID  
AccepterName: 接受者名稱  


### [103] 好友個人資訊更新
```json
{
    "webSocketId": "friend-info-updated",
    "type": 103,
    "success": true,
    "data": {
        "userId": 1,
        "avatar": "32938d30-d57e-4c81-a022-2ff1610cd41d.jpeg",
        "nickname": "小皮球",
        "updateTime": "2025-08-11T03:12:19.959Z"
    },
    "error": null
}
```
userId: 用戶ID  
avatar: 用戶頭像  
nickname: 用戶暱稱  
updateTime: 更新時間  


### [104] 被踢出連線
被踢時會收到
```json
{
    "webSocketId": "connection_kicked",
    "type": 104,
    "success": true,
    "data": {
        "reason": "login_elsewhere",
        "message": "Your account has been logged in elsewhere",
        "timestamp": "2025-09-01T06:01:30.446Z"
    },
    "error": null
}
```


### [200] Unread_Count_Changed
更新未讀訊息數量
```json
{
    "webSocketId": "chatroom_unread_1_1756352110216",
    "type": 200,
    "success": true,
    "data": {
        "roomId": 1,
        "unread": 3,
        "create": "2025-08-28T03:35:10.216Z"
    },
    "error": null
}
```