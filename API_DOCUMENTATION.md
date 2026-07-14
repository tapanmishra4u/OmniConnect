# OmniConnect API Reference

## Overview
OmniConnect provides a RESTful API for sending emails, SMS, and WhatsApp messages with built-in rate limiting, webhook notifications, and credit-based billing.

**Base URL:** `http://localhost:5150` (Development)

---

## Authentication
All endpoints (except tenant registration) require API key authentication via header:
```
X-Tenant-Key: YOUR_API_KEY
```

---

## Endpoints

### 1. Register Tenant
**`POST /api/tenants`**

Register a new tenant account and receive an API key.

**Request Headers:**
- `Content-Type: application/json`

**Request Body:**
```json
{
  "name": "Your Company Name",
  "email": "contact@yourcompany.com",
  "webhookUrl": "https://your-domain.com/webhook" // Optional
}
```

**Response (200 OK):**
```json
{
  "tenantId": 1,
  "apiKey": "550e8400-e29b-41d4-a716-446655440000",
  "credits": 100,
  "message": "Tenant registered successfully. Save your API key securely."
}
```

**Features:**
- Free tier: 100 credits on signup
- Webhook URL: Optional, for receiving status updates
- API Key: Generated automatically, use for all subsequent requests

---

### 2. Send Message
**`POST /api/messages`**

Send an email, SMS, or WhatsApp message.

**Request Headers:**
- `Content-Type: application/json`
- `X-Tenant-Key: YOUR_API_KEY`

**Request Body:**
```json
{
  "type": 0,            // 0=Email, 1=SMS, 2=WhatsApp
  "to": "recipient@example.com",
  "from": "sender@example.com",
  "subject": "Subject Line",  // Required for email, optional for SMS/WhatsApp
  "content": "Message body"
}
```

**Response (200 OK):**
```json
{
  "messageId": 1,
  "status": "Sent",
  "creditsRemaining": 99
}
```

**Response Headers:**
- `X-RateLimit-Limit`: 100 (requests per minute)
- `X-RateLimit-Remaining`: 99
- `X-RateLimit-Reset`: 1707648000 (Unix timestamp)

**Error Responses:**

**401 Unauthorized** (Missing/Invalid API Key)
```json
{
  "error": "Invalid or missing API key"
}
```

**400 Bad Request** (Insufficient Credits)
```json
{
  "error": "Insufficient credits"
}
```

**429 Too Many Requests** (Rate Limit Exceeded)
```json
{
  "error": "Rate limit exceeded. Please try again later."
}
```

**Message Types:**
- `0` - Email (requires `subject`)
- `1` - SMS (phone numbers)
- `2` - WhatsApp (phone numbers)

**Cost:** 1 credit per message

---

### 3. Get Message Details
**`GET /api/messages/{id}`**

Retrieve status and details of a specific message.

**Request Headers:**
- `X-Tenant-Key: YOUR_API_KEY`

**Path Parameters:**
- `id` (integer) - Message ID from send response

**Response (200 OK):**
```json
{
  "messageId": 1,
  "type": "Email",
  "to": "recipient@example.com",
  "status": "Sent",
  "failureReason": null,
  "createdAt": "2026-02-11T09:30:00Z"
}
```

**Error Responses:**

**404 Not Found** (Message not found or belongs to different tenant)
```json
{
  "error": "Message not found"
}
```

**Status Values:**
- `Pending` - Queued for delivery
- `Sent` - Successfully sent to provider
- `Delivered` - Confirmed delivery
- `Failed` - Delivery failed (see `failureReason`)

---

## Webhooks

If you provide a `webhookUrl` during tenant registration, you'll receive HTTP POST notifications when message status changes.

**Webhook Payload:**
```json
{
  "eventType": "message.status_changed",
  "messageId": 1,
  "status": "sent",
  "type": "email",
  "to": "recipient@example.com",
  "timestamp": "2026-02-11T09:30:00Z",
  "webhookId": "abc123def456"
}
```

**Webhook Features:**
- Automatic retry (3 attempts with exponential backoff)
- Delivery logging in your account
- 10-second timeout per request

---

## Rate Limits

**Per Tenant:**
- 100 requests per minute
- 1,000 requests per hour

**Response Headers:**
All authenticated requests include:
- `X-RateLimit-Limit` - Maximum requests per minute
- `X-RateLimit-Remaining` - Remaining requests in current minute
- `X-RateLimit-Reset` - Unix timestamp when limit resets

**Exceeded Limit:**
HTTP 429 with retry-after information

---

## Credits & Billing

**Free Tier:** 100 credits on signup

**Cost per Message:**
- Email: 1 credit
- SMS: 1 credit
- WhatsApp: 1 credit

**Insufficient Credits:**
API returns 400 Bad Request when credits run out.

---

## Testing

Use the included `api-tests.http` file or tools like:
- VS Code REST Client extension
- Postman
- cURL
- Any HTTP client

**Example with cURL:**
```bash
# Register tenant
curl -X POST http://localhost:5150/api/tenants \
  -H "Content-Type: application/json" \
  -d '{"name":"Test Co","email":"test@example.com"}'

# Send email
curl -X POST http://localhost:5150/api/messages \
  -H "Content-Type: application/json" \
  -H "X-Tenant-Key: YOUR_API_KEY" \
  -d '{"type":0,"to":"user@example.com","from":"noreply@test.com","subject":"Hello","content":"Test message"}'

# Check status
curl -X GET http://localhost:5150/api/messages/1 \
  -H "X-Tenant-Key: YOUR_API_KEY"
```

---

## Summary

You have **3 API endpoints:**

| Endpoint | Method | Purpose | Auth Required |
|----------|--------|---------|---------------|
| `/api/tenants` | POST | Register & get API key | No |
| `/api/messages` | POST | Send message (Email/SMS/WhatsApp) | Yes |
| `/api/messages/{id}` | GET | Get message status/details | Yes |

All APIs follow RESTful conventions with proper HTTP status codes, error messages, and rate limiting.
