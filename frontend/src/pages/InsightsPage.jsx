import { useEffect, useState } from 'react'
import BarChart from '../components/BarChart'
import { getInsights, getReport } from '../services/api'

const EMPTY = { from: '', to: '' }

const money = new Intl.NumberFormat('en-ZA', { style: 'currency', currency: 'ZAR' })

const rowsOf = (report, title) => report.sections.find((s) => s.title === title)?.rows ?? []

const spendBar = (label, value) => ({
  label, value, text: money.format(value), tone: value < 0 ? 'rejected' : '',
})

function statusBars(report) {
  const counts = {}
  rowsOf(report, 'Approval status').forEach(([status, , count]) => {
    counts[status] = (counts[status] ?? 0) + count
  })

  return Object.entries(counts).map(([status, count]) => ({
    label: status, value: count, text: String(count), tone: status.toLowerCase(),
  }))
}

function InsightsPage() {
  const [dates, setDates] = useState(EMPTY)
  // The dates behind the charts, so the AI is asked about the same figures
  const [applied, setApplied] = useState(EMPTY)
  const [report, setReport] = useState(null)
  const [ai, setAi] = useState(null)
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)

  useEffect(() => {
    getReport(EMPTY).then(setReport).catch((err) => setError(err.message))
  }, [])

  async function showDates(event) {
    event.preventDefault()
    setError('')
    setBusy(true)
    try {
      setReport(await getReport(dates))
      setApplied(dates)
      setAi(null)
    } catch (err) {
      setError(err.message)
    } finally {
      setBusy(false)
    }
  }

  async function generate() {
    setError('')
    setBusy(true)
    try {
      setAi(await getInsights(applied))
    } catch (err) {
      setError(err.message)
    } finally {
      setBusy(false)
    }
  }

  const change = (e) => setDates({ ...dates, [e.target.name]: e.target.value })

  return (
    <>
      <div className="d-flex flex-wrap justify-content-between align-items-end gap-3 mb-3">
        <h1 className="h3 mb-0">AI Insights</h1>
        <form className="d-flex flex-wrap align-items-end gap-2" onSubmit={showDates}>
          {['from', 'to'].map((name) => (
            <div key={name}>
              <label className="form-label" htmlFor={name}>{name === 'from' ? 'From' : 'To'}</label>
              <input id={name} name={name} type="date" className="form-control"
                value={dates[name]} onChange={change} />
            </div>
          ))}
          <button className="btn btn-outline-secondary" disabled={busy}>Apply</button>
        </form>
      </div>

      {error && <div className="alert alert-danger">{error}</div>}
      {!report && !error && <p>Loading...</p>}

      {report && (
        <>
          <div className="card mb-3">
            <div className="card-body">
              <div className="d-flex flex-wrap justify-content-between align-items-center gap-2">
                <h2 className="h5 mb-0">Insights and recommendations</h2>
                <button className="btn btn-primary" onClick={generate} disabled={busy}>
                  {busy ? 'Working...' : 'Generate with AI'}
                </button>
              </div>

              {ai && (
                <div className="row g-4 mt-1">
                  {[['Insights', ai.insights], ['Recommendations', ai.recommendations]]
                    .map(([title, lines]) => (
                      <div key={title} className="col-lg-6">
                        <h3 className="h6 fw-bold">{title}</h3>
                        <ul className="mb-0">
                          {lines.map((line) => <li key={line} className="mb-2">{line}</li>)}
                        </ul>
                      </div>
                    ))}
                  <p className="small text-muted mb-0">
                    Written by AI from the figures below. Check them before acting.
                  </p>
                </div>
              )}
            </div>
          </div>

          <div className="row g-3 mb-3">
            <div className="col-lg-6">
              <BarChart title="Net spend by month"
                items={rowsOf(report, 'Spend by month').map(([month, , net]) => spendBar(month, net))} />
            </div>
            <div className="col-lg-6">
              <BarChart title="Top vendors by net spend"
                items={rowsOf(report, 'Vendor analysis').slice(0, 8)
                  .map(([vendor, , , net]) => spendBar(vendor, net))} />
            </div>
            <div className="col-lg-6">
              <BarChart title="Documents by status" items={statusBars(report)} />
            </div>
            <div className="col-lg-6">
              <div className="card h-100">
                <div className="card-body">
                  <h2 className="h5 mb-3">Checks</h2>
                  {rowsOf(report, 'Trends and anomalies').map(([check, result]) => (
                    <div key={check} className="mb-2">
                      <strong>{check}</strong>
                      <div className="text-muted">{result}</div>
                    </div>
                  ))}
                </div>
              </div>
            </div>
          </div>
        </>
      )}
    </>
  )
}

export default InsightsPage
