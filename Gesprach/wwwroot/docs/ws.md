---
title: ws文檔

---

## 建立連接

需要先調用 `getWebSocketToken` api 取得 websocket token (簡稱token)

ws url: 

```
ws(wss)://{tenantDomainName}/ws
```

需在 header 或 querystring 帶入 token, 例如:

```
ws://localhost/ws?token=123456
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


### [3] Invite_friend_sent

發出好友邀請

```json
{
  "type": 3,
  "webSocketId": "invite1",
  "payload": {
    "receiverId": 2002
  }
}
```


### [4] Invite_friend_accepted

接受好友邀請

```json
{
  "type": 4,
  "webSocketId": "accept1",
  "payload": {
    "SenderUserId": 2002
  }
}
```


### [5] Invite_friend_rejected

拒絕好友邀請

```json
{
  "type": 5,
  "webSocketId": "reject1",
  "payload": {
    "SenderUserId": 2002
  }
}
```


### [6] Friend_removed

移除好友

```json
{
  "type": 6,
  "webSocketId": "remove1",
  "payload": {
    "userIdB": 2002
  }
}
```


### [7] Blacklist_added

添加黑名單

```json
{
  "type": 7,
  "webSocketId": "black1",
  "payload": {
    "blackUserId": 2
  }
}
```


### [8] Blacklist_removed

移除黑名單

```json
{
  "type": 8,
  "webSocketId": "black2",
  "payload": {
    "blackUserId": 2
  }
}
```


### [9] SyncConactHistory

同步通訊錄

```json
{
  "type": 9,
  "webSocketId": "sync1",
  "payload": {
    "historyId": 0
  }
}
```


### [10] SyncMessageHistory

同步聊天歷史紀錄

```json
{
  "type": 10,
  "payload": {
    "historyId": 0
  }
}

```


### [11] Message_added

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