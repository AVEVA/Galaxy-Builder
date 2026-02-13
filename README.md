# 🌌 Galaxy Builder tool from OPC UA & MQTT

## Overview
This project provides a **WinForms-based application** that connects to both **OPC UA servers** and **MQTT brokers**, dynamically generates ISA-95-compliant hierarchical structures, and integrates them into **AVEVA System Platform (Galaxy)** using the **ArchestrA GRAccess API**.

It automates:
- OPC UA namespace browsing and object ingestion  
- MQTT topic parsing into templates and instances  
- Dynamic creation, update, and synchronization of Galaxy templates, instances, attributes, IO and historical configuration   

The system enables seamless integration by synchronizing OPC UA data and MQTT messages with the System Platform Galaxy environment at runtime after deployment

---

## 🧩 Core Features

### 🔌 OPC UA Integration
- Connects to OPC UA servers with **Anonymous**, **Username/Password**, or **Certificate-based authentication**
- Browses full OPC UA node hierarchies recursively
- Supports **secure connections** with configurable security policies and message modes
- Exports selected nodes to JSON (`OPCUA.json`) for ingestion

### 📡 MQTT Integration
- Connects to MQTT brokers with optional **TLS support**
- Dynamically builds hierarchical templates and instances from live MQTT topics
- Subscribes to wildcard (`#`) topics and visualizes payloads in a TreeView UI
- Optionally subscribes to multiple topics at once
- Generates `MQTT.json` models for Galaxy ingestion

### 🏗️ Galaxy Creation & Editing
- Uses the **ArchestrA GRAccess API** to:
  - Create new Galaxies from template
  - Generate ISA-95 hierarchy (`$Enterprise`, `$Site`, `$Area`, etc.)
  - Create User Defined Objects (UDOs), templates, and instances  
  - Add or remove templates, UDAs, and instances dynamically
- Supports bidirectional updates via the **GalaxyChangeApplier** module

### ⚙️ MQTT Connection Service
A robust and reusable service for managing MQTT client connections with dependency injection and structured logging.

---

## 🪶 Architecture

```text
+---------------------------+
|       OPC UA Server       |
+------------+--------------+
             |
             v
     [MainForm - OPCUABrowser]
             |
             v
+---------------------------+
|  JSON Generator (OPCUA/MQTT)  |
+---------------------------+
             |
             v
+---------------------------+
| ArchestrA GRAccess Engine |
|   (Create & Edit Galaxy)  |
+---------------------------+
```

---

## 💡 Modules

| Module | Description |
|--------|-------------|
| **CreateGalaxyFromOPCUA** | Imports OPC UA structure and builds Galaxy templates |
| **CreateGalaxyFromMQTT** | Imports MQTT topic structure into Galaxy |
| **EditGalaxyHelper** | Provides CRUD operations for Galaxy templates and attributes |
| **GalaxyChangeApplier** | Applies diff-based updates when name space for got change |
| **MqttConnectionService** | Handles MQTT connections using `MQTTnet` |
| **MainForm** | UI logic for OPC UA connectivity and browsing , and importing |
| **MQTTUserControl** | UI logic for MQTT visualization and ingestion |

---

## 🧰 Prerequisites

- **Visual Studio 2022 or higher**
- **.NET 10**
- **AVEVA System Platform GRAccess Toolkit**
    The C# project depends on the Galaxy Repository Access library ArchestrA.GRAccess.dll, which is installed by AVEVA System Platform at C:\Program Files (x86)\Common Files\ArchestrA\ArchestrA.GRAccess.dll.
    This file needs to be copied to the folder containing the GalaxyBuilder source code to compile the solution successfully.
- **MQTTnet** NuGet package
- **OPC Foundation UA .NET SDK**
- On machines without .NET 10 (such as AVEVA System Platform 2023R2SP1), .NET 10 needs to be installed separately.


- ## Testing Tool Outputs Prerequisites
- For end-to-end data communication, select the following components under AVEVA Communication Drivers Pack in the AVEVA System Platform installer.
    - PCS Plug-In
    - Standards - MQTT

---

## 🚀 Getting Started

1. **Clone the repository**
   ```bash
   git clone https://github.com/AVEVA/Galaxy-Builder
   ```

2. **Open in Visual Studio**

3. **Configure OPC UA Connection**
   - Set endpoint URL in the UI (e.g., `opc.tcp://localhost:4840`)
   - Choose security mode and policy

4. **Configure MQTT Broker**
   - Enter broker URL (`broker.hivemq.com`)
   - Optionally enable TLS and credentials
   - Optionally enter topics to subscribe to. Each topic should be on a separate line in the Topics text box.

5. **Generate Galaxy**
   - Select nodes or topics
   - Click **Generate Galaxy**
   - Monitor log output for status

---

## 🧠 Key Concepts

- **TemplateManager**: Manages templates, attributes, and instances from OPC/MQTT
- **Instance Mapping**: Maintains relationships between AppServer instances and source nodes
- **ISA Levels**: `$Enterprise → $Site → $Area → $Line → $Cell → $Equipment → $Function`
- **JSON Import**: Intermediate format for creating or updating Galaxy structures

---

## 🧪 Example Workflow for OPC UA

1. Connect to an OPC UA server  
2. Browse and select desired nodes  
3. Export as `OPCUA.json`  
4. Use `CreateGalaxyFromOPCUA` to import the JSON file into an AVEVA System Platform Galaxy
5. In Operations Control Management Console (OCMC), configure the OPC UA client driver and enable PCS with the PCS Scope Name matching the name of OPCUA provider specified when creating the galaxy. 

## 🧪 Example Workflow for MQTT
1. Connect to MQTT broker and generate templates dynamically
2. Select desired nodes
3. Export as `MQTT.json`  
4. Use `CreateGalaxyFromMQTT` to import the JSON file into an AVEVA System Platform Galaxy
5. In OCMC, configure the MQTT client driver and enable PCS with the PCS Scope Name matching the name of MQTT provider specified when creating the galaxy. 

---

## 🛡️ Security Notes

- Sensitive credentials (Galaxy or MQTT) should **not** be hardcoded.  
- Use **Windows Credential Manager** or encrypted config files.
- TLS is supported for MQTT connections.  
- OPC UA supports full certificate-based validation.

---




