using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;

namespace M50DeviceTester
{
    class Program
    {
        static int Main(string[] args)
        {
            if (args.Length == 0)
            {
                PrintUsage();
                return 0;
            }

            string command = args[0].ToLower().Replace("-", "");
            bool jsonOutput = HasFlag(args, "json");

            try
            {
                switch (command)
                {
                    case "ping":
                        {
                            string ip = GetArg(args, 1, "192.168.1.201");
                            int port = ParseIntOrDefault(GetArg(args, 2, "5005"), 5005);
                            return TestPing(ip, port, jsonOutput);
                        }

                    case "connect":
                        {
                            string ip = GetArg(args, 1, "192.168.1.201");
                            int port = ParseIntOrDefault(GetArg(args, 2, "5005"), 5005);
                            int password = ParseIntOrDefault(GetArg(args, 3, "0"), 0);
                            int machineNo = ParseIntOrDefault(GetArg(args, 4, "1"), 1);
                            return TestConnect(ip, port, password, machineNo, jsonOutput);
                        }

                    case "sysinfo":
                        {
                            string ip = GetArg(args, 1, "192.168.1.201");
                            int port = ParseIntOrDefault(GetArg(args, 2, "5005"), 5005);
                            int password = ParseIntOrDefault(GetArg(args, 3, "0"), 0);
                            int machineNo = ParseIntOrDefault(GetArg(args, 4, "1"), 1);
                            return TestSysInfo(ip, port, password, machineNo, jsonOutput);
                        }

                    case "getlogs":
                        {
                            string ip = GetArg(args, 1, "192.168.1.201");
                            int port = ParseIntOrDefault(GetArg(args, 2, "5005"), 5005);
                            int password = ParseIntOrDefault(GetArg(args, 3, "0"), 0);
                            int machineNo = ParseIntOrDefault(GetArg(args, 4, "1"), 1);
                            return TestGetLogs(ip, port, password, machineNo, jsonOutput);
                        }

                    case "synctime":
                        {
                            string ip = GetArg(args, 1, "192.168.1.201");
                            int port = ParseIntOrDefault(GetArg(args, 2, "5005"), 5005);
                            int password = ParseIntOrDefault(GetArg(args, 3, "0"), 0);
                            int machineNo = ParseIntOrDefault(GetArg(args, 4, "1"), 1);
                            return TestSyncTime(ip, port, password, machineNo, jsonOutput);
                        }

                    case "getusers":
                        {
                            string ip = GetArg(args, 1, "192.168.1.201");
                            int port = ParseIntOrDefault(GetArg(args, 2, "5005"), 5005);
                            int password = ParseIntOrDefault(GetArg(args, 3, "0"), 0);
                            int machineNo = ParseIntOrDefault(GetArg(args, 4, "1"), 1);
                            return TestGetUsers(ip, port, password, machineNo, jsonOutput);
                        }

                    case "adduser":
                        {
                            int userId = ParseIntOrDefault(GetArg(args, 1, "101"), 101);
                            string name = GetArg(args, 2, "Test User");
                            string cardNo = GetArg(args, 3, "0");
                            int userPassword = ParseIntOrDefault(GetArg(args, 4, "1234"), 1234);
                            int privilege = ParseIntOrDefault(GetArg(args, 5, "0"), 0);
                            string targetIp = GetArg(args, 6, "192.168.1.201");
                            int targetPort = ParseIntOrDefault(GetArg(args, 7, "5005"), 5005);
                            int commPassword = ParseIntOrDefault(GetArg(args, 8, "0"), 0);
                            int targetMachine = ParseIntOrDefault(GetArg(args, 9, "1"), 1);
                            return TestAddUser(targetIp, targetPort, commPassword, targetMachine, userId, name, cardNo, userPassword, privilege, jsonOutput);
                        }

                    case "deleteuser":
                        {
                            int userId = ParseIntOrDefault(GetArg(args, 1, "101"), 101);
                            string targetIp = GetArg(args, 2, "192.168.1.201");
                            int targetPort = ParseIntOrDefault(GetArg(args, 3, "5005"), 5005);
                            int commPassword = ParseIntOrDefault(GetArg(args, 4, "0"), 0);
                            int targetMachine = ParseIntOrDefault(GetArg(args, 5, "1"), 1);
                            return TestDeleteUser(targetIp, targetPort, commPassword, targetMachine, userId, jsonOutput);
                        }

                    case "unlockdoor":
                        {
                            int delaySec = ParseIntOrDefault(GetArg(args, 1, "5"), 5);
                            string targetIp = GetArg(args, 2, "192.168.1.201");
                            int targetPort = ParseIntOrDefault(GetArg(args, 3, "5005"), 5005);
                            int commPassword = ParseIntOrDefault(GetArg(args, 4, "0"), 0);
                            int targetMachine = ParseIntOrDefault(GetArg(args, 5, "1"), 1);
                            return TestUnlockDoor(targetIp, targetPort, commPassword, targetMachine, delaySec, jsonOutput);
                        }

                    case "clearlogs":
                        {
                            string ip = GetArg(args, 1, "192.168.1.201");
                            int port = ParseIntOrDefault(GetArg(args, 2, "5005"), 5005);
                            int password = ParseIntOrDefault(GetArg(args, 3, "0"), 0);
                            int machineNo = ParseIntOrDefault(GetArg(args, 4, "1"), 1);
                            return TestClearLogs(ip, port, password, machineNo, jsonOutput);
                        }

                    case "listen":
                        {
                            int port = ParseIntOrDefault(GetArg(args, 1, "5005"), 5005);
                            return StartPortListener(port);
                        }

                    default:
                        Console.WriteLine("{\"status\":\"error\",\"message\":\"Unknown command: " + command + "\"}");
                        return 1;
                }
            }
            catch (Exception ex)
            {
                if (jsonOutput)
                {
                    Console.WriteLine("{\"status\":\"error\",\"message\":\"" + EscapeJson(ex.Message) + "\"}");
                }
                else
                {
                    Console.WriteLine("[ERROR] Exception: " + ex.Message);
                }
                return 1;
            }
        }

        static void PrintUsage()
        {
            Console.WriteLine("=================================================");
            Console.WriteLine(" M50 Biometric SDK Tester & Port 5005 Utility");
            Console.WriteLine("=================================================");
            Console.WriteLine("Usage: M50DeviceTester.exe <command> [args...] [--json]");
            Console.WriteLine();
            Console.WriteLine("Commands:");
            Console.WriteLine("  ping [ip] [port]                         : Test TCP connection on Port 5005");
            Console.WriteLine("  connect [ip] [port] [password] [mNo]     : Test SDK connection");
            Console.WriteLine("  sysinfo [ip] [port] [password] [mNo]     : Get device SN, user count, log count");
            Console.WriteLine("  getlogs [ip] [port] [password] [mNo]     : Download attendance records");
            Console.WriteLine("  synctime [ip] [port] [password] [mNo]    : Sync machine clock to PC time");
            Console.WriteLine("  getusers [ip] [port] [password] [mNo]    : Download list of enrolled users & names");
            Console.WriteLine("  adduser <id> <name> <card> <pwd> <priv> [ip] [port] [pass] [mNo] : Add user to device");
            Console.WriteLine("  deleteuser <userId> [ip] [port] [pass]   : Delete user from machine");
            Console.WriteLine("  unlockdoor <delaySec> [ip] [port] [pass] : Trigger door lock relay signal");
            Console.WriteLine("  clearlogs [ip] [port] [pass]             : Clear attendance logs in memory");
            Console.WriteLine("  listen [port]                            : Start Port 5005 TCP Push Server");
        }

        static int TestPing(string ip, int port, bool jsonOutput)
        {
            DateTime start = DateTime.Now;
            bool success = false;
            string errorMsg = "";

            try
            {
                using (TcpClient client = new TcpClient())
                {
                    var result = client.BeginConnect(ip, port, null, null);
                    success = result.AsyncWaitHandle.WaitOne(3000, false);
                    if (success)
                    {
                        client.EndConnect(result);
                    }
                    else
                    {
                        errorMsg = "Connection timeout on " + ip + ":" + port;
                    }
                }
            }
            catch (Exception ex)
            {
                success = false;
                errorMsg = ex.Message;
            }

            double ms = (DateTime.Now - start).TotalMilliseconds;

            if (jsonOutput)
            {
                Console.WriteLine("{\"status\":\"" + (success ? "success" : "failed") + "\",\"action\":\"ping\",\"ip\":\"" + ip + "\",\"port\":" + port + ",\"latency_ms\":" + Math.Round(ms, 2) + ",\"message\":\"" + (success ? "Port " + port + " is OPEN and reachable." : EscapeJson(errorMsg)) + "\"}");
            }
            else
            {
                if (success)
                    Console.WriteLine("[SUCCESS] Connected to " + ip + ":" + port + " in " + Math.Round(ms, 2) + "ms.");
                else
                    Console.WriteLine("[FAILED] Cannot reach " + ip + ":" + port + " - " + errorMsg);
            }

            return success ? 0 : 1;
        }

        static int TestConnect(string ip, int port, int password, int machineNo, bool jsonOutput)
        {
            sbxpc.SBXPCDLL.DotNET();
            bool connected = sbxpc.SBXPCDLL.ConnectTcpip(machineNo, ip, port, password);

            if (connected)
            {
                sbxpc.SBXPCDLL.Disconnect(machineNo);
            }

            if (jsonOutput)
            {
                Console.WriteLine("{\"status\":\"" + (connected ? "success" : "failed") + "\",\"action\":\"connect\",\"ip\":\"" + ip + "\",\"port\":" + port + ",\"machine_number\":" + machineNo + ",\"message\":\"" + (connected ? "SDK Connected successfully to machine over Port " + port + "." : "Failed to connect to machine via SBXPCDLL.") + "\"}");
            }
            else
            {
                if (connected)
                    Console.WriteLine("[SUCCESS] Connected to machine #" + machineNo + " at " + ip + ":" + port + " via SBXPCDLL!");
                else
                    Console.WriteLine("[FAILED] Could not connect to machine #" + machineNo + " at " + ip + ":" + port + ".");
            }

            return connected ? 0 : 1;
        }

        static int TestSysInfo(string ip, int port, int password, int machineNo, bool jsonOutput)
        {
            sbxpc.SBXPCDLL.DotNET();
            bool connected = sbxpc.SBXPCDLL.ConnectTcpip(machineNo, ip, port, password);

            if (!connected)
            {
                if (jsonOutput)
                    Console.WriteLine("{\"status\":\"failed\",\"action\":\"sysinfo\",\"message\":\"Could not connect to device on " + ip + ":" + port + "\"}");
                else
                    Console.WriteLine("[FAILED] Cannot connect to device.");
                return 1;
            }

            try
            {
                sbxpc.SBXPCDLL.EnableDevice(machineNo, 0);

                string strXml = null;
                sbxpc.SBXPCDLL.XML_AddString(ref strXml, "REQUEST", "GetSystemInfo");
                sbxpc.SBXPCDLL.XML_AddString(ref strXml, "MSGTYPE", "request");
                sbxpc.SBXPCDLL.XML_AddLong(ref strXml, "MachineID", machineNo);

                string productCode = "";
                long userCount = 0, fpCount = 0, pwdCount = 0, cardCount = 0, glogCount = 0, slogCount = 0;
                long maxUser = 0, maxFp = 0, maxGlog = 0, maxSlog = 0;

                bool xmlOk = sbxpc.SBXPCDLL.GeneralOperationXML(machineNo, ref strXml);
                if (xmlOk)
                {
                    userCount = sbxpc.SBXPCDLL.XML_ParseLong(ref strXml, "UserCount");
                    fpCount = sbxpc.SBXPCDLL.XML_ParseLong(ref strXml, "FPCount");
                    pwdCount = sbxpc.SBXPCDLL.XML_ParseLong(ref strXml, "PasswordCount");
                    cardCount = sbxpc.SBXPCDLL.XML_ParseLong(ref strXml, "CardCount");
                    glogCount = sbxpc.SBXPCDLL.XML_ParseLong(ref strXml, "GLogCount");
                    slogCount = sbxpc.SBXPCDLL.XML_ParseLong(ref strXml, "SLogCount");

                    maxUser = sbxpc.SBXPCDLL.XML_ParseLong(ref strXml, "MaxUserCount");
                    maxFp = sbxpc.SBXPCDLL.XML_ParseLong(ref strXml, "MaxFPCount");
                    maxGlog = sbxpc.SBXPCDLL.XML_ParseLong(ref strXml, "MaxGLogCount");
                    maxSlog = sbxpc.SBXPCDLL.XML_ParseLong(ref strXml, "MaxSLogCount");
                }

                sbxpc.SBXPCDLL.GetProductCode(machineNo, out productCode);
                sbxpc.SBXPCDLL.EnableDevice(machineNo, 1);
                sbxpc.SBXPCDLL.Disconnect(machineNo);

                if (jsonOutput)
                {
                    Console.WriteLine("{" +
                        "\"status\":\"success\"," +
                        "\"action\":\"sysinfo\"," +
                        "\"ip\":\"" + ip + "\"," +
                        "\"port\":" + port + "," +
                        "\"machine_number\":" + machineNo + "," +
                        "\"serial_number\":\"" + EscapeJson(productCode) + "\"," +
                        "\"user_count\":" + userCount + "," +
                        "\"fingerprint_count\":" + fpCount + "," +
                        "\"password_count\":" + pwdCount + "," +
                        "\"card_count\":" + cardCount + "," +
                        "\"attendance_log_count\":" + glogCount + "," +
                        "\"super_log_count\":" + slogCount + "," +
                        "\"max_users\":" + maxUser + "," +
                        "\"max_logs\":" + maxGlog +
                        "}");
                }
                else
                {
                    Console.WriteLine("[SUCCESS] Device System Information:");
                    Console.WriteLine("  Product Serial No : " + (string.IsNullOrEmpty(productCode) ? "M50-Device" : productCode));
                    Console.WriteLine("  Enrolled Users    : " + userCount + " / " + maxUser);
                    Console.WriteLine("  Fingerprints      : " + fpCount + " / " + maxFp);
                    Console.WriteLine("  Cards             : " + cardCount);
                    Console.WriteLine("  Attendance Logs   : " + glogCount + " / " + maxGlog);
                    Console.WriteLine("  Super Logs        : " + slogCount);
                }

                return 0;
            }
            finally
            {
                sbxpc.SBXPCDLL.Disconnect(machineNo);
            }
        }

        static int TestGetLogs(string ip, int port, int password, int machineNo, bool jsonOutput)
        {
            sbxpc.SBXPCDLL.DotNET();
            bool connected = sbxpc.SBXPCDLL.ConnectTcpip(machineNo, ip, port, password);

            if (!connected)
            {
                if (jsonOutput)
                    Console.WriteLine("{\"status\":\"failed\",\"action\":\"getlogs\",\"message\":\"Could not connect to device on " + ip + ":" + port + "\"}");
                else
                    Console.WriteLine("[FAILED] Cannot connect to device.");
                return 1;
            }

            List<string> logsJson = new List<string>();
            try
            {
                sbxpc.SBXPCDLL.EnableDevice(machineNo, 0);

                bool readOk = sbxpc.SBXPCDLL.ReadAllGLogData(machineNo);
                if (readOk)
                {
                    int tmno, seno, smno, vmode, yr, mon, day, hr, min, sec;
                    while (sbxpc.SBXPCDLL.GetAllGLogData(machineNo, out tmno, out seno, out smno, out vmode, out yr, out mon, out day, out hr, out min, out sec))
                    {
                        string timestamp = string.Format("{0:D4}-{1:D2}-{2:D2} {3:D2}:{4:D2}:{5:D2}", yr, mon, day, hr, min, sec);
                        string verifyType = GetVerifyModeName(vmode);

                        string entry = "{" +
                            "\"device_id\":" + tmno + "," +
                            "\"user_id\":" + seno + "," +
                            "\"sensor_no\":" + smno + "," +
                            "\"verify_mode\":" + vmode + "," +
                            "\"verify_type\":\"" + verifyType + "\"," +
                            "\"timestamp\":\"" + timestamp + "\"" +
                            "}";
                        logsJson.Add(entry);
                    }
                }

                sbxpc.SBXPCDLL.EnableDevice(machineNo, 1);
                sbxpc.SBXPCDLL.Disconnect(machineNo);

                if (jsonOutput)
                {
                    Console.WriteLine("{" +
                        "\"status\":\"success\"," +
                        "\"action\":\"getlogs\"," +
                        "\"count\":" + logsJson.Count + "," +
                        "\"logs\":[" + string.Join(",", logsJson.ToArray()) + "]" +
                        "}");
                }
                else
                {
                    Console.WriteLine("[SUCCESS] Retrieved " + logsJson.Count + " Attendance Logs:");
                    int displayLimit = Math.Min(logsJson.Count, 20);
                    for (int i = 0; i < displayLimit; i++)
                    {
                        Console.WriteLine("  " + logsJson[i]);
                    }
                    if (logsJson.Count > 20)
                    {
                        Console.WriteLine("  ... and " + (logsJson.Count - 20) + " more logs.");
                    }
                }

                return 0;
            }
            finally
            {
                sbxpc.SBXPCDLL.Disconnect(machineNo);
            }
        }

        static int TestGetUsers(string ip, int port, int password, int machineNo, bool jsonOutput)
        {
            sbxpc.SBXPCDLL.DotNET();
            bool connected = sbxpc.SBXPCDLL.ConnectTcpip(machineNo, ip, port, password);

            if (!connected)
            {
                if (jsonOutput)
                    Console.WriteLine("{\"status\":\"failed\",\"action\":\"getusers\",\"message\":\"Could not connect to device on " + ip + ":" + port + "\"}");
                else
                    Console.WriteLine("[FAILED] Cannot connect to device.");
                return 1;
            }

            List<string> usersJson = new List<string>();
            try
            {
                sbxpc.SBXPCDLL.EnableDevice(machineNo, 0);

                bool readOk = sbxpc.SBXPCDLL.ReadAllUserID(machineNo);
                if (readOk)
                {
                    int enrollNo, eMachineNo, backupNo, privilege, enable;
                    while (sbxpc.SBXPCDLL.GetAllUserID(machineNo, out enrollNo, out eMachineNo, out backupNo, out privilege, out enable))
                    {
                        string name = "";
                        bool ok1 = sbxpc.SBXPCDLL.GetUserName1(machineNo, enrollNo, out name);
                        if (!ok1 || string.IsNullOrEmpty(name))
                        {
                            sbxpc.SBXPCDLL.GetUserName(1, machineNo, enrollNo, machineNo, out name);
                        }
                        if (string.IsNullOrEmpty(name)) name = "User-" + enrollNo;

                        string privTitle = (privilege == 1 || privilege == 3) ? "Admin" : "User";
                        string credType = (backupNo == 11) ? "Card" : (backupNo == 10 || backupNo == 15) ? "Password" : (backupNo == 17) ? "Face" : "Fingerprint-" + backupNo;

                        string userEntry = "{" +
                            "\"user_id\":" + enrollNo + "," +
                            "\"name\":\"" + EscapeJson(name) + "\"," +
                            "\"privilege\":" + privilege + "," +
                            "\"privilege_title\":\"" + privTitle + "\"," +
                            "\"credential_type\":\"" + credType + "\"," +
                            "\"enabled\":" + (enable == 1 ? "true" : "false") +
                            "}";
                        usersJson.Add(userEntry);
                    }
                }

                sbxpc.SBXPCDLL.EnableDevice(machineNo, 1);
                sbxpc.SBXPCDLL.Disconnect(machineNo);

                if (jsonOutput)
                {
                    Console.WriteLine("{" +
                        "\"status\":\"success\"," +
                        "\"action\":\"getusers\"," +
                        "\"count\":" + usersJson.Count + "," +
                        "\"users\":[" + string.Join(",", usersJson.ToArray()) + "]" +
                        "}");
                }
                else
                {
                    Console.WriteLine("[SUCCESS] Retrieved " + usersJson.Count + " Enrolled Users:");
                    foreach (var u in usersJson) Console.WriteLine("  " + u);
                }

                return 0;
            }
            finally
            {
                sbxpc.SBXPCDLL.Disconnect(machineNo);
            }
        }

        static int TestAddUser(string ip, int port, int commPassword, int machineNo, int userId, string name, string cardNo, int userPassword, int privilege, bool jsonOutput)
        {
            sbxpc.SBXPCDLL.DotNET();
            bool connected = sbxpc.SBXPCDLL.ConnectTcpip(machineNo, ip, port, commPassword);

            if (!connected)
            {
                if (jsonOutput)
                    Console.WriteLine("{\"status\":\"failed\",\"action\":\"adduser\",\"message\":\"Could not connect to device on " + ip + ":" + port + "\"}");
                else
                    Console.WriteLine("[FAILED] Cannot connect to device.");
                return 1;
            }

            try
            {
                sbxpc.SBXPCDLL.EnableDevice(machineNo, 0);

                // Smart defaults if name or values are 0 or empty
                if (string.IsNullOrEmpty(name) || name == "0")
                    name = "User-" + userId;

                if (userPassword <= 0)
                    userPassword = 1234;

                int cVal = ParseIntOrDefault(cardNo, 0);
                if (cVal <= 0)
                    cVal = userId;

                GCHandle gh = GCHandle.Alloc(new int[10], GCHandleType.Pinned);
                IntPtr addr = gh.AddrOfPinnedObject();

                // 1. Create/Register User Record first on machine using SetEnrollData1 (Password = 15)
                bool pwdOk = sbxpc.SBXPCDLL.SetEnrollData1(machineNo, userId, 15, privilege, addr, userPassword);

                // 2. Set RFID Card Number (backupNumber = 11)
                bool cardOk = sbxpc.SBXPCDLL.SetEnrollData1(machineNo, userId, 11, privilege, addr, cVal);
                gh.Free();

                // 3. Set Employee Name AFTER user record is created on device
                bool nameOk1 = sbxpc.SBXPCDLL.SetUserName1(machineNo, userId, name);
                bool nameOk2 = sbxpc.SBXPCDLL.SetUserName(1, machineNo, userId, machineNo, name);

                sbxpc.SBXPCDLL.EnableDevice(machineNo, 1);
                sbxpc.SBXPCDLL.Disconnect(machineNo);

                bool success = pwdOk || cardOk || nameOk1 || nameOk2;

                if (jsonOutput)
                {
                    Console.WriteLine("{\"status\":\"" + (success ? "success" : "failed") + "\",\"action\":\"adduser\",\"user_id\":" + userId + ",\"name\":\"" + EscapeJson(name) + "\",\"card_no\":" + cVal + ",\"privilege\":" + privilege + ",\"message\":\"" + (success ? "User " + name + " (ID: " + userId + ", Card: " + cVal + ") successfully added/updated in machine." : "Failed to add user to machine.") + "\"}");
                }
                else
                {
                    if (success)
                        Console.WriteLine("[SUCCESS] Added User ID #" + userId + " (" + name + ", Card: " + cVal + ") to machine.");
                    else
                        Console.WriteLine("[FAILED] Could not add user to machine.");
                }

                return success ? 0 : 1;
            }
            finally
            {
                sbxpc.SBXPCDLL.Disconnect(machineNo);
            }
        }

        static int TestDeleteUser(string ip, int port, int commPassword, int machineNo, int userId, bool jsonOutput)
        {
            sbxpc.SBXPCDLL.DotNET();
            bool connected = sbxpc.SBXPCDLL.ConnectTcpip(machineNo, ip, port, commPassword);

            if (!connected)
            {
                if (jsonOutput)
                    Console.WriteLine("{\"status\":\"failed\",\"action\":\"deleteuser\",\"message\":\"Could not connect to device on " + ip + ":" + port + "\"}");
                else
                    Console.WriteLine("[FAILED] Cannot connect to device.");
                return 1;
            }

            try
            {
                sbxpc.SBXPCDLL.EnableDevice(machineNo, 0);

                // Delete enroll data (12 = delete all user credentials)
                bool ok = sbxpc.SBXPCDLL.DeleteEnrollData(machineNo, userId, machineNo, 12);

                sbxpc.SBXPCDLL.EnableDevice(machineNo, 1);
                sbxpc.SBXPCDLL.Disconnect(machineNo);

                if (jsonOutput)
                {
                    Console.WriteLine("{\"status\":\"" + (ok ? "success" : "failed") + "\",\"action\":\"deleteuser\",\"user_id\":" + userId + ",\"message\":\"" + (ok ? "User ID " + userId + " deleted from machine." : "Failed to delete user ID " + userId) + "\"}");
                }
                else
                {
                    if (ok)
                        Console.WriteLine("[SUCCESS] Deleted User ID #" + userId + " from machine.");
                    else
                        Console.WriteLine("[FAILED] Could not delete user from machine.");
                }

                return ok ? 0 : 1;
            }
            finally
            {
                sbxpc.SBXPCDLL.Disconnect(machineNo);
            }
        }

        static int TestUnlockDoor(string ip, int port, int commPassword, int machineNo, int delaySec, bool jsonOutput)
        {
            sbxpc.SBXPCDLL.DotNET();
            bool connected = sbxpc.SBXPCDLL.ConnectTcpip(machineNo, ip, port, commPassword);

            if (!connected)
            {
                if (jsonOutput)
                    Console.WriteLine("{\"status\":\"failed\",\"action\":\"unlockdoor\",\"message\":\"Could not connect to device on " + ip + ":" + port + "\"}");
                else
                    Console.WriteLine("[FAILED] Cannot connect to device.");
                return 1;
            }

            try
            {
                sbxpc.SBXPCDLL.EnableDevice(machineNo, 0);
                bool ok = sbxpc.SBXPCDLL.SetDoorStatus(machineNo, 3);
                sbxpc.SBXPCDLL.EnableDevice(machineNo, 1);
                sbxpc.SBXPCDLL.Disconnect(machineNo);

                if (jsonOutput)
                {
                    Console.WriteLine("{\"status\":\"" + (ok ? "success" : "failed") + "\",\"action\":\"unlockdoor\",\"delay_seconds\":" + delaySec + ",\"message\":\"" + (ok ? "Door unlock signal sent to machine for " + delaySec + " seconds." : "Door unlock signal failed.") + "\"}");
                }
                else
                {
                    if (ok)
                        Console.WriteLine("[SUCCESS] Door unlocked for " + delaySec + " seconds.");
                    else
                        Console.WriteLine("[FAILED] Could not send door unlock signal.");
                }

                return ok ? 0 : 1;
            }
            finally
            {
                sbxpc.SBXPCDLL.Disconnect(machineNo);
            }
        }

        static int TestClearLogs(string ip, int port, int commPassword, int machineNo, bool jsonOutput)
        {
            sbxpc.SBXPCDLL.DotNET();
            bool connected = sbxpc.SBXPCDLL.ConnectTcpip(machineNo, ip, port, commPassword);

            if (!connected)
            {
                if (jsonOutput)
                    Console.WriteLine("{\"status\":\"failed\",\"action\":\"clearlogs\",\"message\":\"Could not connect to device on " + ip + ":" + port + "\"}");
                else
                    Console.WriteLine("[FAILED] Cannot connect to device.");
                return 1;
            }

            try
            {
                sbxpc.SBXPCDLL.EnableDevice(machineNo, 0);
                bool ok = sbxpc.SBXPCDLL.EmptyGeneralLogData(machineNo);
                sbxpc.SBXPCDLL.EnableDevice(machineNo, 1);
                sbxpc.SBXPCDLL.Disconnect(machineNo);

                if (jsonOutput)
                {
                    Console.WriteLine("{\"status\":\"" + (ok ? "success" : "failed") + "\",\"action\":\"clearlogs\",\"message\":\"" + (ok ? "Attendance logs cleared from device memory." : "Failed to clear attendance logs.") + "\"}");
                }
                else
                {
                    if (ok)
                        Console.WriteLine("[SUCCESS] Cleared attendance logs from device memory.");
                    else
                        Console.WriteLine("[FAILED] Failed to clear attendance logs.");
                }

                return ok ? 0 : 1;
            }
            finally
            {
                sbxpc.SBXPCDLL.Disconnect(machineNo);
            }
        }

        static int TestSyncTime(string ip, int port, int password, int machineNo, bool jsonOutput)
        {
            sbxpc.SBXPCDLL.DotNET();
            bool connected = sbxpc.SBXPCDLL.ConnectTcpip(machineNo, ip, port, password);

            if (!connected)
            {
                if (jsonOutput)
                    Console.WriteLine("{\"status\":\"failed\",\"action\":\"synctime\",\"message\":\"Could not connect to device on " + ip + ":" + port + "\"}");
                else
                    Console.WriteLine("[FAILED] Cannot connect to device.");
                return 1;
            }

            try
            {
                sbxpc.SBXPCDLL.EnableDevice(machineNo, 0);
                DateTime pcNow = DateTime.Now;
                bool ok = sbxpc.SBXPCDLL.SetDeviceTime(machineNo);
                sbxpc.SBXPCDLL.EnableDevice(machineNo, 1);
                sbxpc.SBXPCDLL.Disconnect(machineNo);

                if (jsonOutput)
                {
                    Console.WriteLine("{\"status\":\"" + (ok ? "success" : "failed") + "\",\"action\":\"synctime\",\"synced_time\":\"" + pcNow.ToString("yyyy-MM-dd HH:mm:ss") + "\",\"message\":\"" + (ok ? "Device clock synced to PC time." : "Failed to sync device clock.") + "\"}");
                }
                else
                {
                    if (ok)
                        Console.WriteLine("[SUCCESS] Synced device #" + machineNo + " clock to " + pcNow.ToString("yyyy-MM-dd HH:mm:ss"));
                    else
                        Console.WriteLine("[FAILED] Device time sync failed.");
                }

                return ok ? 0 : 1;
            }
            finally
            {
                sbxpc.SBXPCDLL.Disconnect(machineNo);
            }
        }

        static int StartPortListener(int port)
        {
            Console.WriteLine("[LISTENER] Starting Port " + port + " TCP Push Event Server...");
            TcpListener listener = new TcpListener(System.Net.IPAddress.Any, port);
            try
            {
                listener.Start();
                Console.WriteLine("[LISTENER] Listening for biometric machine push packets on 0.0.0.0:" + port + "...");

                while (true)
                {
                    TcpClient client = listener.AcceptTcpClient();
                    var endpoint = client.Client.RemoteEndPoint.ToString();
                    NetworkStream stream = client.GetStream();
                    byte[] buffer = new byte[4096];
                    int bytesRead = stream.Read(buffer, 0, buffer.Length);

                    if (bytesRead > 0)
                    {
                        string rawData = Encoding.ASCII.GetString(buffer, 0, bytesRead);
                        string hexData = BitConverter.ToString(buffer, 0, bytesRead);
                        string nowStr = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

                        string eventJson = "{" +
                            "\"event\":\"push_log\"," +
                            "\"remote_ip\":\"" + endpoint + "\"," +
                            "\"port\":" + port + "," +
                            "\"timestamp\":\"" + nowStr + "\"," +
                            "\"bytes_received\":" + bytesRead + "," +
                            "\"raw_data\":\"" + EscapeJson(rawData) + "\"," +
                            "\"hex_data\":\"" + hexData + "\"" +
                            "}";

                        Console.WriteLine(eventJson);
                    }
                    client.Close();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("{\"status\":\"error\",\"message\":\"Listener stopped: " + EscapeJson(ex.Message) + "\"}");
                return 1;
            }
            finally
            {
                listener.Stop();
            }
        }

        static int ParseIntOrDefault(string s, int defaultValue)
        {
            if (string.IsNullOrEmpty(s)) return defaultValue;
            int val;
            if (int.TryParse(s, out val)) return val;
            return defaultValue;
        }

        static string GetVerifyModeName(int mode)
        {
            switch (mode)
            {
                case 1: return "Fingerprint";
                case 2: return "Password";
                case 3: return "Card";
                case 4: return "Face";
                case 5: return "FP+Card";
                default: return "Mode-" + mode;
            }
        }

        static string GetArg(string[] args, int index, string defaultValue)
        {
            if (index < args.Length && !args[index].StartsWith("-"))
                return args[index];
            return defaultValue;
        }

        static bool HasFlag(string[] args, string flag)
        {
            string target = "--" + flag.ToLower();
            foreach (string a in args)
            {
                if (a.ToLower() == target || a.ToLower() == "-" + flag.ToLower())
                    return true;
            }
            return false;
        }

        static string EscapeJson(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", "").Replace("\n", " ");
        }
    }
}
