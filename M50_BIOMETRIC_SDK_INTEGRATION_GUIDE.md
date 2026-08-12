# M50 / SBXPCDLL Biometric SDK Complete Integration & Technical Guide

This document serves as an exhaustive technical guide and AI context document for integrating **M50 / Realtime Biometric Machines** (Port 5005) into software applications (Laravel, PHP, Node.js, C#, Python).

---

## 1. System Architecture Overview

The M50 Biometric SDK relies on native C/C++ DLLs (**`SBXPCDLL64.dll`** for 64-bit processes, **`SBXPCDLL.dll`** for 32-bit processes).

```
                      +------------------------------------------+
                      |         M50 Biometric Hardware           |
                      |          IP: 192.168.1.201               |
                      +-------------------+----------------------+
                                          |
                        Port 5005 (TCP)   |   Port 5005 (TCP Push)
                        Active Connection |   Real-Time Event Stream
                                          v
                      +-------------------+----------------------+
                      |      M50DeviceTester.exe (C# CLI Bridge) |
                      |    Loads SBXPCDLL64.dll & SBPCCOMM64.dll |
                      +-------------------+----------------------+
                                          | JSON Output (--json)
                                          v
                      +-------------------+----------------------+
                      | Web Application / Backend Service        |
                      | (Laravel PHP / Node.js / Python / C#)    |
                      +------------------------------------------+
```

### Communication Modes

1. **Active Connection Mode (Client -> Machine)**:
   - Your application connects directly to the device IP on **Port 5005**.
   - Used for downloading attendance logs, adding/updating users, fetching device stats, syncing clocks, and unlocking doors.

2. **Real-Time Push Log Mode (Machine -> Server)**:
   - The biometric device automatically connects to your server on **Port 5005** whenever an employee scans a finger, face, or card.
   - Your application listens on TCP Port 5005 to process real-time attendance punches as they happen.

---

## 2. Required Native Libraries

To execute SDK commands on Windows, the following DLL files **MUST** be placed in the same folder as the compiled binary (`M50DeviceTester.exe`):

| DLL Filename | Target Architecture | Description |
| :--- | :--- | :--- |
| `SBXPCDLL64.dll` | x64 (64-bit) | Main SDK library for 64-bit Windows applications |
| `SBXPCDLL.dll` | x86 (32-bit) | Main SDK library for 32-bit Windows applications |
| `SBPCCOMM64.dll` / `SBPCCOMM.dll` | x64 / x86 | Low-level TCP/IP network protocol driver |
| `GEN_FONT64.dll` / `GEN_FONT.dll` | x64 / x86 | Character encoding & font rendering driver |

---

## 3. Complete SDK Function Reference (`sbxpc.SBXPCDLL`)

### A. Connection Management

#### `DotNET()`
- **Description**: Initializes the .NET P/Invoke bindings and auto-selects 32-bit or 64-bit DLL.
- **Syntax**: `void sbxpc.SBXPCDLL.DotNET()`

#### `ConnectTcpip(dwMachineNumber, lpszIPAddress, dwPortNo, dwPassWord)`
- **Description**: Establishes a TCP/IP connection to the device on Port 5005.
- **Parameters**:
  - `dwMachineNumber` *(int)*: Machine ID (Default `1`).
  - `lpszIPAddress` *(string)*: IP address of device (e.g. `"192.168.1.201"`).
  - `dwPortNo` *(int)*: Target TCP port (Default `5005`).
  - `dwPassWord` *(int)*: Device communication password (Default `0`).
- **Return**: `bool` (`true` if connected, `false` otherwise).

#### `Disconnect(dwMachineNumber)`
- **Description**: Closes connection to device.
- **Syntax**: `void sbxpc.SBXPCDLL.Disconnect(int dwMachineNumber)`

#### `EnableDevice(dwMachineNumber, bFlag)`
- **Description**: Enables (`1`) or disables (`0`) the device touch screen & keypad. Always set to `0` during user/log data operations to prevent race conditions during sync.

---

### B. User Enrollment & Management (CRUD)

> [!CRITICAL]
> **Order of Operations when Adding Users**:
> You **MUST** call `SetEnrollData1` (to register the user record ID in machine memory) **BEFORE** calling `SetUserName1`. If `SetUserName1` is called first, the machine will reject the name because the User ID record does not exist yet.

#### `SetEnrollData1(dwMachineNumber, dwEnrollNumber, dwBackupNumber, dwPrivilege, dwEnrollData, dwPassWord)`
- **Description**: Creates or updates user credentials and enrollment data.
- **Backup Numbers (`dwBackupNumber`)**:
  - `15`: PIN Password
  - `11`: RFID Card Number
  - `16`: Department ID
  - `14`: User Access Control Timezone
  - `0 - 9`: Fingerprint Templates
  - `17`: Face Template
- **Privileges (`dwPrivilege`)**:
  - `0`: Normal User
  - `1`: Administrator

#### `SetUserName1(dwMachineNumber, dwEnrollNumber, lpszUserName)` & `SetUserName(dwDeviceKind, dwMachineNumber, dwEnrollNumber, dwEMachineNumber, lpszUserName)`
- **Description**: Sets the employee name string for an enrolled User ID.
- **Example C#**:
  ```csharp
  // 1. Create user record on device using SetEnrollData1 (Password = 15)
  GCHandle gh = GCHandle.Alloc(new int[10], GCHandleType.Pinned);
  IntPtr addr = gh.AddrOfPinnedObject();
  sbxpc.SBXPCDLL.SetEnrollData1(machineNo, userId, 15, privilege, addr, userPassword);

  // 2. Set RFID Card Number (Card = 11)
  sbxpc.SBXPCDLL.SetEnrollData1(machineNo, userId, 11, privilege, addr, cardNo);
  gh.Free();

  // 3. Set Name AFTER user record exists
  sbxpc.SBXPCDLL.SetUserName1(machineNo, userId, "AKANKASH SHARMA");
  sbxpc.SBXPCDLL.SetUserName(1, machineNo, userId, machineNo, "AKANKASH SHARMA");
  ```

#### `GetUserName1(dwMachineNumber, dwEnrollNumber, out string lpszUserName)`
- **Description**: Retrieves the employee name for a given User ID.

#### `ReadAllUserID(dwMachineNumber)` & `GetAllUserID(dwMachineNumber, out dwEnrollNumber, out dwEMachineNumber, out dwBackupNumber, out dwPrivilege, out dwEnable)`
- **Description**: Downloads the index of all enrolled users from device memory.

#### `DeleteEnrollData(dwMachineNumber, dwEnrollNumber, dwEMachineNumber, dwBackupNumber)`
- **Description**: Deletes user data. Set `dwBackupNumber = 12` to delete the user completely.

---

### C. Attendance Log Management

#### `ReadAllGLogData(dwMachineNumber)` & `GetAllGLogData(dwMachineNumber, out tmno, out seno, out smno, out vmode, out yr, out mon, out day, out hr, out min, out sec)`
- **Description**: Downloads all general punch logs from machine memory.
- **Verification Modes (`vmode`)**:
  - `1`: Fingerprint
  - `2`: Password
  - `3`: RFID Card
  - `4`: Face
  - `5`: FP + Card

#### `ReadGeneralLogData_Ext` & `GetGeneralLogData_Ext`
- **Description**: Downloads punch logs along with recorded body temperature (for thermal M50 models).

#### `EmptyGeneralLogData(dwMachineNumber)`
- **Description**: Clears attendance logs from device memory.

---

### D. Access Control & System Operations

#### `SetDoorStatus(dwMachineNumber, dwStatus)`
- **Description**: Triggers door lock relay.
  - `3`: Door Open signal
  - `5`: Close / Reboot

#### `SetDeviceTime(dwMachineNumber)`
- **Description**: Syncs machine clock to PC system clock.

#### `GeneralOperationXML(dwMachineNumber, ref string strXml)`
- **Description**: Executes XML query operations (`GetSystemInfo`, `GetCommParam`, `SetCommParam`, `RemoteEnroll`).

---

## 4. C# CLI Bridge (`M50DeviceTester.exe`) Usage

The CLI bridge wraps native DLL calls and produces structured JSON output.

### CLI Syntax:
```bash
M50DeviceTester.exe <command> [args...] [--json]
```

### Supported Commands & Parameters:

| Command | Arguments | Description |
| :--- | :--- | :--- |
| `ping` | `<ip> [port]` | Rapid TCP socket check on Port 5005 |
| `connect` | `<ip> [port] [password] [machineNo]` | Test SDK connection handshake |
| `sysinfo` | `<ip> [port] [password] [machineNo]` | Get Serial Number, User Count, Log Count |
| `getlogs` | `<ip> [port] [password] [machineNo]` | Download raw attendance punch logs |
| `getusers` | `<ip> [port] [password] [machineNo]` | Download enrolled user list & names |
| `adduser` | `<userId> <name> <cardNo> <password> <privilege> <ip> [port] [pass] [mNo]` | Add user to device |
| `deleteuser`| `<userId> <ip> [port] [pass] [mNo]` | Delete user from device |
| `unlockdoor`| `<delaySec> <ip> [port] [pass] [mNo]` | Trigger door relay open signal |
| `clearlogs` | `<ip> [port] [pass] [mNo]` | Clear log buffer on device |
| `listen` | `[port]` | Start local TCP server on Port 5005 to catch push logs |

---

## 5. Web Application Integration Examples

### A. PHP / Laravel Integration Example

In your Laravel project (e.g. `BiometricSyncService.php`):

```php
namespace App\Services;

use Illuminate\Support\Facades\Process;

class BiometricSyncService 
{
    private $testerPath = 'C:\\Users\\ankit\\Downloads\\Sample_M50 3\\M50DeviceTester\\bin\\Debug\\M50DeviceTester.exe';

    public function downloadAttendanceLogs($ip = '192.168.1.201', $port = 5005) 
    {
        $cmd = "\"{$this->testerPath}\" getlogs {$ip} {$port} 0 1 --json";
        $output = shell_exec($cmd);
        $data = json_decode($output, true);

        if ($data && $data['status'] === 'success') {
            foreach ($data['logs'] as $log) {
                // Save to database
                \App\Models\BiometricPunchLog::create([
                    'device_id' => $log['device_id'],
                    'user_id' => $log['user_id'],
                    'punch_time' => $log['timestamp'],
                    'verify_type' => $log['verify_type'],
                    'sensor_no' => $log['sensor_no']
                ]);
            }
            return count($data['logs']);
        }
        return false;
    }

    public function addUserToDevice($userId, $name, $cardNo = '0', $ip = '192.168.1.201', $port = 5005) 
    {
        $nameEscaped = escapeshellarg($name);
        $cmd = "\"{$this->testerPath}\" adduser {$userId} {$nameEscaped} {$cardNo} 1234 0 {$ip} {$port} 0 1 --json";
        $output = shell_exec($cmd);
        return json_decode($output, true);
    }
}
```

---

### B. Node.js Express Integration Example

```js
const { execFile } = require('child_process');
const path = require('path');

const TESTER_EXE = 'C:\\Users\\ankit\\Downloads\\Sample_M50 3\\M50DeviceTester\\bin\\Debug\\M50DeviceTester.exe';

function fetchAttendanceLogs(ip, port, callback) {
    execFile(TESTER_EXE, ['getlogs', ip, String(port), '0', '1', '--json'], (err, stdout) => {
        try {
            const data = JSON.parse(stdout);
            callback(null, data);
        } catch (e) {
            callback(e);
        }
    });
}
```

---

### C. Live Port 5005 Real-Time Push Listener (Node.js Socket Server)

To listen for real-time scans pushed directly by M50 machines:

```js
const net = require('net');

const server = net.createServer((socket) => {
    console.log(`[PUSH EVENT] Machine Connected: ${socket.remoteAddress}`);

    socket.on('data', (data) => {
        const hexData = data.toString('hex').toUpperCase();
        const asciiData = data.toString('ascii');
        console.log(`[REALTIME SCAN] Received ${data.length} bytes:`, asciiData);

        // Parse punch details and process attendance...
    });
});

server.listen(5005, () => {
    console.log('Real-Time Biometric Push Listener running on Port 5005');
});
```

---

## 6. Troubleshooting & Gotchas

1. **`System.FormatException` during argument parsing**:
   - Ensure positional arguments match command syntax. The CLI tool uses `ParseIntOrDefault` to fall back safely to defaults if numeric arguments are omitted or invalid.

2. **Name returns as `User-{ID}` instead of custom string**:
   - Occurs if `SetUserName1` is called before `SetEnrollData1`. Always register the user record ID with `SetEnrollData1` **FIRST**, then set the name string.

3. **DLL Not Found Errors (`DllNotFoundException`)**:
   - `SBXPCDLL64.dll`, `SBPCCOMM64.dll`, and `GEN_FONT64.dll` must all be located in the working directory of the process running the SDK.

4. **Firewall Block on Port 5005**:
   - Ensure Windows Firewall permits incoming & outgoing TCP traffic on Port 5005 for both Active Connection Mode and Real-Time Push Server Mode.
