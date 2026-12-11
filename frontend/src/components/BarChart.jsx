// Horizontal bars. Each item: { label, value, text, tone }
function BarChart({ title, items }) {
  const largest = Math.max(...items.map((item) => Math.abs(item.value)), 1)

  return (
    <div className="card h-100">
      <div className="card-body">
        <h2 className="h5 mb-3">{title}</h2>
        {items.length === 0 && <p className="text-muted mb-0">No data yet.</p>}
        {items.map((item) => (
          <div key={item.label} className="bar-row" title={`${item.label}: ${item.text}`}>
            <span>{item.label}</span>
            <span>
              <span className={`bar-fill ${item.tone ? `bar-${item.tone}` : ''}`}
                style={{ width: `${(Math.abs(item.value) / largest) * 100}%` }} />
            </span>
            <span className="bar-value">{item.text}</span>
          </div>
        ))}
      </div>
    </div>
  )
}

export default BarChart
