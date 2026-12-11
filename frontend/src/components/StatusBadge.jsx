// status is Draft, Pending, Approved or Rejected
function StatusBadge({ status }) {
  return <span className={`badge status-${status.toLowerCase()}`}>{status}</span>
}

export default StatusBadge