const express = require('express');
const { execFile } = require('child_process');
const path = require('path');
const net = require('net');
const fs = require('fs');

const app = express();
const PORT = 8080;

app.use(express.json());
app.use(express.static(path.join(__dirname, 'public')));

const TESTER_EXE = path.join(__dirname, '..', 'M50DeviceTester', 'bin', 'Debug', 'M50DeviceTester.exe');
const DEVICES_FILE = path.join(__dirname, 'devices.json');

let tcpListenerServer = null;
let listenerPort = 5005;
let sseClients = [];
let liveEventsLog = [];

function loadDevices() {
    try {
        if (fs.existsSync(DEVICES_FILE)) {
            const data = fs.readFileSync(DEVICES_FILE, 'utf8');
            const parsed = JSON.parse(data);
            if (Array.isArray(parsed) && parsed.length > 0) return parsed;
        }
    } catch (err) {
        console.error('[Device Registry] Error loading devices.json:', err.message);
    }
    const defaultDevices = [
        {
            id: 'dev_1',
            name: 'M50 Biometric Machine (S-FB6K)',
            ip: '192.168.1.33',
            port: 5005,
            password: 0,
            machineNo: 1,
            location: 'Facility Main Gate',
            enabled: true
        }
    ];
    saveDevices(defaultDevices);
    return defaultDevices;
}

function saveDevices(devices) {
    try {
        fs.writeFileSync(DEVICES_FILE, JSON.stringify(devices, null, 2), 'utf8');
        return true;
    } catch (err) {
        console.error('[Device Registry] Error saving devices.json:', err.message);
        return false;
    }
}

function runTesterCommand(args, callback) {
    execFile(TESTER_EXE, args, { timeout: 20000 }, (error, stdout, stderr) => {
        let output = (stdout || '').trim();
        if (!output) {
            output = (stderr || '').trim();
        }

        try {
            const parsed = JSON.parse(output);
            callback(null, parsed);
        } catch (e) {
            if (error) {
                callback(null, {
                    status: 'error',
                    message: output || error.message || 'Execution error'
                });
            } else {
                callback(null, {
                    status: 'success',
                    raw_output: output
                });
            }
        }
    });
}

// Device Registry Routes
app.get('/api/devices', (req, res) => {
    const devices = loadDevices();
    res.json({ status: 'success', devices });
});

app.post('/api/devices/add', (req, res) => {
    const { name, ip, port = 5005, password = 0, machineNo = 1, location = '' } = req.body;
    if (!ip || !name) {
        return res.json({ status: 'failed', message: 'Machine Name and IP Address are required.' });
    }

    const devices = loadDevices();
    const newDev = {
        id: 'dev_' + Date.now(),
        name: name.trim(),
        ip: ip.trim(),
        port: parseInt(port, 10) || 5005,
        password: parseInt(password, 10) || 0,
        machineNo: parseInt(machineNo, 10) || 1,
        location: (location || '').trim(),
        enabled: true
    };

    devices.push(newDev);
    if (saveDevices(devices)) {
        res.json({ status: 'success', message: `Machine "${newDev.name}" registered successfully.`, device: newDev, devices });
    } else {
        res.json({ status: 'failed', message: 'Failed to write device registry to disk.' });
    }
});

app.post('/api/devices/update', (req, res) => {
    const { id, name, ip, port, password, machineNo, location, enabled } = req.body;
    if (!id) {
        return res.json({ status: 'failed', message: 'Device ID is required.' });
    }

    const devices = loadDevices();
    const idx = devices.findIndex(d => d.id === id);
    if (idx === -1) {
        return res.json({ status: 'failed', message: `Device with ID ${id} not found.` });
    }

    devices[idx] = {
        ...devices[idx],
        name: name ? name.trim() : devices[idx].name,
        ip: ip ? ip.trim() : devices[idx].ip,
        port: port !== undefined ? parseInt(port, 10) : devices[idx].port,
        password: password !== undefined ? parseInt(password, 10) : devices[idx].password,
        machineNo: machineNo !== undefined ? parseInt(machineNo, 10) : devices[idx].machineNo,
        location: location !== undefined ? location.trim() : devices[idx].location,
        enabled: enabled !== undefined ? Boolean(enabled) : devices[idx].enabled
    };

    if (saveDevices(devices)) {
        res.json({ status: 'success', message: 'Device updated successfully.', device: devices[idx], devices });
    } else {
        res.json({ status: 'failed', message: 'Failed to update device registry.' });
    }
});

app.post('/api/devices/delete', (req, res) => {
    const { id } = req.body;
    if (!id) {
        return res.json({ status: 'failed', message: 'Device ID is required.' });
    }

    let devices = loadDevices();
    const initialCount = devices.length;
    devices = devices.filter(d => d.id !== id);

    if (devices.length === initialCount) {
        return res.json({ status: 'failed', message: `Device with ID ${id} not found.` });
    }

    if (saveDevices(devices)) {
        res.json({ status: 'success', message: 'Device removed from registry.', devices });
    } else {
        res.json({ status: 'failed', message: 'Failed to save updated registry.' });
    }
});

app.post('/api/devices/ping-all', async (req, res) => {
    const devices = loadDevices().filter(d => d.enabled !== false);
    if (devices.length === 0) {
        return res.json({ status: 'failed', message: 'No enabled devices found in registry.' });
    }

    const results = [];
    for (const dev of devices) {
        await new Promise((resolve) => {
            runTesterCommand(['ping', dev.ip, String(dev.port), '--json'], (err, result) => {
                results.push({
                    deviceId: dev.id,
                    name: dev.name,
                    ip: dev.ip,
                    port: dev.port,
                    location: dev.location,
                    online: result && result.status === 'success',
                    result: result
                });
                resolve();
            });
        });
    }

    const onlineCount = results.filter(r => r.online).length;
    res.json({
        status: 'success',
        total: results.length,
        onlineCount,
        offlineCount: results.length - onlineCount,
        devices: results
    });
});

app.post('/api/devices/synctime-all', async (req, res) => {
    const devices = loadDevices().filter(d => d.enabled !== false);
    if (devices.length === 0) {
        return res.json({ status: 'failed', message: 'No enabled devices registered.' });
    }

    const results = [];
    for (const dev of devices) {
        await new Promise((resolve) => {
            runTesterCommand(['synctime', dev.ip, String(dev.port), String(dev.password), String(dev.machineNo), '--json'], (err, result) => {
                results.push({
                    deviceId: dev.id,
                    name: dev.name,
                    ip: dev.ip,
                    success: result && result.status === 'success',
                    result: result
                });
                resolve();
            });
        });
    }

    const successCount = results.filter(r => r.success).length;
    res.json({
        status: successCount > 0 ? 'success' : 'failed',
        total: results.length,
        successCount,
        failedCount: results.length - successCount,
        details: results
    });
});

app.post('/api/devices/batch-adduser-all', async (req, res) => {
    const { users = [], deviceIds = null } = req.body;
    let devices = loadDevices().filter(d => d.enabled !== false);

    if (Array.isArray(deviceIds) && deviceIds.length > 0) {
        devices = devices.filter(d => deviceIds.includes(d.id));
    }

    if (devices.length === 0) {
        return res.json({ status: 'failed', message: 'No target devices available.' });
    }

    if (!Array.isArray(users) || users.length === 0) {
        return res.json({ status: 'failed', message: 'No users provided for multi-device deployment.' });
    }

    const deviceSummaries = [];
    for (const dev of devices) {
        const userResults = [];
        for (const u of users) {
            const uId = String(u.userId || u.employeeCode || 100);
            const name = String(u.name || (u.firstName + ' ' + (u.lastName || '')).trim() || ('User-' + uId));
            const cardNo = String(u.cardNo || 0);
            const userPwd = String(u.password || 1234);
            const priv = String(u.privilege || 0);

            await new Promise((resolve) => {
                runTesterCommand(['adduser', uId, name, cardNo, userPwd, priv, dev.ip, String(dev.port), String(dev.password), String(dev.machineNo), '--json'], (err, result) => {
                    userResults.push({
                        userId: uId,
                        name: name,
                        success: result && result.status === 'success',
                        result: result
                    });
                    resolve();
                });
            });
        }

        const successCount = userResults.filter(r => r.success).length;
        deviceSummaries.push({
            deviceId: dev.id,
            deviceName: dev.name,
            ip: dev.ip,
            totalUsers: userResults.length,
            successCount,
            failedCount: userResults.length - successCount,
            userResults
        });
    }

    res.json({
        status: 'success',
        deviceCount: devices.length,
        devices: deviceSummaries
    });
});

// Single Machine API Routes
app.post('/api/ping', (req, res) => {
    const { ip = '192.168.1.33', port = 5005 } = req.body;
    runTesterCommand(['ping', ip, String(port), '--json'], (err, result) => {
        res.json(result);
    });
});

app.post('/api/connect', (req, res) => {
    const { ip = '192.168.1.33', port = 5005, password = 0, machineNo = 1 } = req.body;
    runTesterCommand(['connect', ip, String(port), String(password), String(machineNo), '--json'], (err, result) => {
        res.json(result);
    });
});

app.post('/api/sysinfo', (req, res) => {
    const { ip = '192.168.1.33', port = 5005, password = 0, machineNo = 1 } = req.body;
    runTesterCommand(['sysinfo', ip, String(port), String(password), String(machineNo), '--json'], (err, result) => {
        res.json(result);
    });
});

app.post('/api/logs', (req, res) => {
    const { ip = '192.168.1.33', port = 5005, password = 0, machineNo = 1 } = req.body;
    runTesterCommand(['getlogs', ip, String(port), String(password), String(machineNo), '--json'], (err, result) => {
        res.json(result);
    });
});

app.post('/api/synctime', (req, res) => {
    const { ip = '192.168.1.33', port = 5005, password = 0, machineNo = 1 } = req.body;
    runTesterCommand(['synctime', ip, String(port), String(password), String(machineNo), '--json'], (err, result) => {
        res.json(result);
    });
});

app.post('/api/users', (req, res) => {
    const { ip = '192.168.1.33', port = 5005, password = 0, machineNo = 1 } = req.body;
    runTesterCommand(['getusers', ip, String(port), String(password), String(machineNo), '--json'], (err, result) => {
        res.json(result);
    });
});

app.post('/api/adduser', (req, res) => {
    const { ip = '192.168.1.33', port = 5005, password = 0, machineNo = 1, userId = 101, name = 'New User', cardNo = '0', userPassword = 1234, privilege = 0 } = req.body;
    runTesterCommand(['adduser', String(userId), name, String(cardNo), String(userPassword), String(privilege), ip, String(port), String(password), String(machineNo), '--json'], (err, result) => {
        res.json(result);
    });
});

app.post('/api/batch-adduser', async (req, res) => {
    const { ip = '192.168.1.33', port = 5005, password = 0, machineNo = 1, users = [] } = req.body;

    if (!Array.isArray(users) || users.length === 0) {
        return res.json({ status: 'failed', message: 'No users provided for batch import.' });
    }

    const results = [];
    for (const u of users) {
        const uId = String(u.userId || u.employeeCode || 100);
        const name = String(u.name || (u.firstName + ' ' + (u.lastName || '')).trim() || ('User-' + uId));
        const cardNo = String(u.cardNo || 0);
        const userPwd = String(u.password || 1234);
        const priv = String(u.privilege || 0);

        await new Promise((resolve) => {
            runTesterCommand(['adduser', uId, name, cardNo, userPwd, priv, ip, String(port), String(password), String(machineNo), '--json'], (err, result) => {
                results.push({
                    userId: uId,
                    name: name,
                    success: result && result.status === 'success',
                    result: result
                });
                resolve();
            });
        });
    }

    const successCount = results.filter(r => r.success).length;
    res.json({
        status: successCount > 0 ? 'success' : 'failed',
        total: results.length,
        successCount: successCount,
        failedCount: results.length - successCount,
        details: results
    });
});

app.post('/api/deleteuser', (req, res) => {
    const { ip = '192.168.1.33', port = 5005, password = 0, machineNo = 1, userId = 101 } = req.body;
    runTesterCommand(['deleteuser', String(userId), ip, String(port), String(password), String(machineNo), '--json'], (err, result) => {
        res.json(result);
    });
});

app.post('/api/unlockdoor', (req, res) => {
    const { ip = '192.168.1.33', port = 5005, password = 0, machineNo = 1, delaySec = 5 } = req.body;
    runTesterCommand(['unlockdoor', String(delaySec), ip, String(port), String(password), String(machineNo), '--json'], (err, result) => {
        res.json(result);
    });
});

app.post('/api/clearlogs', (req, res) => {
    const { ip = '192.168.1.33', port = 5005, password = 0, machineNo = 1 } = req.body;
    runTesterCommand(['clearlogs', ip, String(port), String(password), String(machineNo), '--json'], (err, result) => {
        res.json(result);
    });
});

// Port 5005 TCP Push Server Control
app.post('/api/listener/start', (req, res) => {
    const port = parseInt(req.body.port || 5005, 10);

    if (tcpListenerServer) {
        return res.json({ status: 'running', port: listenerPort, message: `Listener already active on Port ${listenerPort}` });
    }

    try {
        tcpListenerServer = net.createServer((socket) => {
            const rawAddress = socket.remoteAddress || '';
            const clientIp = rawAddress.replace(/^.*:/, '') + ':' + socket.remotePort;
            const pureIp = rawAddress.replace(/^.*:/, '');

            const devices = loadDevices();
            const matchedDev = devices.find(d => d.ip === pureIp || d.ip === rawAddress);

            socket.on('data', (data) => {
                const hexStr = data.toString('hex').toUpperCase().match(/.{1,2}/g).join(' ');
                const asciiStr = data.toString('ascii').replace(/[^\x20-\x7E]/g, '.');
                const nowStr = new Date().toISOString().replace('T', ' ').substring(0, 19);

                const eventData = {
                    id: Date.now(),
                    timestamp: nowStr,
                    remote: clientIp,
                    ip: pureIp,
                    port: port,
                    byteCount: data.length,
                    hex: hexStr,
                    ascii: asciiStr,
                    machineName: matchedDev ? matchedDev.name : 'Unknown Device',
                    location: matchedDev ? matchedDev.location : 'Unregistered IP',
                    machineNo: matchedDev ? matchedDev.machineNo : 1
                };

                liveEventsLog.unshift(eventData);
                if (liveEventsLog.length > 200) liveEventsLog.pop();

                broadcastSSE(eventData);
            });

            socket.on('error', (err) => {
                console.error('[TCP Listener Socket Error]', err.message);
            });
        });

        tcpListenerServer.on('error', (err) => {
            tcpListenerServer = null;
            res.json({ status: 'error', message: `Port ${port} error: ${err.message}` });
        });

        tcpListenerServer.listen(port, () => {
            listenerPort = port;
            res.json({ status: 'started', port: port, message: `Live Push Listener started on Port ${port}` });
        });
    } catch (ex) {
        res.json({ status: 'error', message: ex.message });
    }
});

app.post('/api/listener/stop', (req, res) => {
    if (!tcpListenerServer) {
        return res.json({ status: 'stopped', message: 'Listener is not currently running.' });
    }

    tcpListenerServer.close(() => {
        tcpListenerServer = null;
        res.json({ status: 'stopped', message: `Port ${listenerPort} Listener stopped.` });
    });
});

app.get('/api/listener/status', (req, res) => {
    res.json({
        active: tcpListenerServer !== null,
        port: listenerPort,
        eventCount: liveEventsLog.length,
        events: liveEventsLog.slice(0, 50)
    });
});

// SSE Stream
app.get('/api/events', (req, res) => {
    res.setHeader('Content-Type', 'text/event-stream');
    res.setHeader('Cache-Control', 'no-cache');
    res.setHeader('Connection', 'keep-alive');

    sseClients.push(res);

    req.on('close', () => {
        sseClients = sseClients.filter(c => c !== res);
    });
});

function broadcastSSE(data) {
    sseClients.forEach(client => {
        client.write(`data: ${JSON.stringify(data)}\n\n`);
    });
}

// 404 handler for API routes to guarantee JSON error response (prevents DOCTYPE HTML crashes in frontend)
app.use('/api/*', (req, res) => {
    res.status(404).json({
        status: 'error',
        message: `API endpoint ${req.originalUrl} not found.`
    });
});

app.listen(PORT, () => {
    console.log(`=================================================`);
    console.log(` M50 Biometric SDK Web Diagnostic Server Running`);
    console.log(` Web Dashboard : http://localhost:${PORT}`);
    console.log(` Port 5005 SDK : Ready for active/push testing`);
    console.log(` Devices Registered: ${loadDevices().length}`);
    console.log(`=================================================`);
});

