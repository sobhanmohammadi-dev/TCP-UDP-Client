# Simple Chat Application using TCP and UDP in C#

## Overview

This project implements a lightweight, console-based chat application using **C#** and **.NET**. Communication is split into two protocols:

- **TCP** (Transmission Control Protocol) for reliable login, session management, and disconnection detection.
- **UDP** (User Datagram Protocol) for fast, low-overhead message broadcasting among connected clients.

The server accepts multiple clients, each of which logs in via TCP and then sends chat messages via UDP. The server relays those messages to all other connected clients.

---

## Architecture

### Components

- **Server**  
  - TCP listener on port `8888`  
  - UDP listener on port `9999`  
  - Maintains a dictionary of connected users with their TCP stream and UDP endpoint.

- **Client**  
  - TCP connection to the server for login and keep-alive monitoring.  
  - UDP socket bound to an ephemeral port for sending/receiving chat messages.  
  - Two background threads: one for receiving UDP messages, one for monitoring the TCP connection.

---

## Communication Protocols

### 1. Login (TCP)

When a client starts, it:

1. Connects to the server via TCP (`127.0.0.1:8888`).
2. Sends a login string:  
   `LOGIN:<username>:<udpPort>`  
   Example: `LOGIN:Alice:52341`
3. The server extracts the username and UDP port, builds a `UserInfo` object with:
   - Username
   - TCP client reference (for keep-alive detection)
   - UDP endpoint (`IP + port` taken from the client’s public IP and the announced UDP port)
4. The server adds the user to the internal dictionary and broadcasts a system message to all other clients: `Alice joined the room.`

> **Why the UDP port is sent via TCP?**  
> Because the UDP socket is bound to an ephemeral port chosen by the OS. The client must inform the server of that port so the server can send UDP datagrams back to the correct client endpoint.

### 2. Chat Messages (UDP)

Once logged in, a client sends chat messages directly to the server’s UDP endpoint (`127.0.0.1:9999`).  
Format: `<username>:<message>`  
Example: `Alice:Hello everyone!`

The server receives the raw UDP datagram, splits it into sender and text, then **re‑sends the exact same byte array to every other connected client’s UDP endpoint**.