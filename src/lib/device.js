// A random ID for this browser, so we can tell your own reports from others.
// It isn't linked to a name or an account.

const DEVICE_KEY = 'kraan.device'

let deviceId = null

export function getDeviceId() {
  if (deviceId) return deviceId
  try {
    deviceId = localStorage.getItem(DEVICE_KEY)
    if (!deviceId) {
      deviceId = crypto.randomUUID()
      localStorage.setItem(DEVICE_KEY, deviceId)
    }
  } catch {
    // Private mode: keep the same ID in memory for this visit.
    deviceId ||= crypto.randomUUID()
  }
  return deviceId
}
