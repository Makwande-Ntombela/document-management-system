import { useEffect, useState } from 'react'
import { getReport, getReportFile } from '../services/api'
import AiInsights from '../components/AiInsights'

const EMPTY = { from: '', to: '', vendor: '', status: '', min: '', max: '' }

const money = new Intl.NumberFormat('en-ZA', { style: 'currency', currency: 'ZAR' })

function ReportsPage() {
  const [filters, setFilters] = useState(EMPTY)
  // The filters behind the figures on screen, so exports always match them
  const [applied, setApplied] = useState(EMPTY)
  const [report, setReport] = useState(null)
  const [error, setError] = useState('')

  useEffect(() => {
    getReport(EMPTY).then(setReport).catch((err) => setError(err.message))
  }, [])

  const change = (e) => setFilters({ ...filters, [e.target.name]: e.target.value })

  async function show(next) {
    setError('')
    try {
      setReport(await getReport(next))
      setApplied(next)
    } catch (err) {
      setError(err.message)
    }
  }

  function submit(e) {
    e.preventDefault()
    show(filters)
  }

  function clear() {
    setFilters(EMPTY)
    show(EMPTY)
  }

  async function download(format, extension) {
    setError('')
    try {
      const url = URL.createObjectURL(await getReportFile(format, applied))
      const link = document.createElement('a')
      link.href = url
      link.download = `report.${extension}`
      link.click()
      URL.revokeObjectURL(url)
    } catch (err) {
      setError(err.message)
    }
  }

  const field = (name, label, type) => (
    <div className="col-6 col-md-2">
      <label className="form-label small" htmlFor={name}>{label}</label>
      <input id={name} name={name} type={type} step={type === 'number' ? '0.01' : undefined}
        className="form-control form-control-sm" value={filters[name]} onChange={change} />
    </div>
  )

  return (
    <>
      <h1 className="h3 mb-3">Reports</h1>

      <form className="row g-2 mb-3" onSubmit={submit}>
        {field('from', 'From date', 'date')}
        {field('to', 'To date', 'date')}
        {field('vendor', 'Vendor', 'text')}
        <div className="col-6 col-md-2">
          <label className="form-label small" htmlFor="status">Status</label>
          <select id="status" name="status" className="form-select form-select-sm"
            value={filters.status} onChange={change}>
            <option value="">All</option>
            <option>Pending</option>
            <option>Approved</option>
            <option>Rejected</option>
          </select>
        </div>
        {field('min', 'Min amount', 'number')}
        {field('max', 'Max amount', 'number')}
        <div className="col-12 d-flex flex-wrap gap-2">
          <button className="btn btn-primary btn-sm">Show report</button>
          <button type="button" className="btn btn-outline-secondary btn-sm" onClick={clear}>
            Clear
          </button>
          <button type="button" className="btn btn-outline-danger btn-sm ms-auto"
            onClick={() => download('pdf', 'pdf')}>
            Export PDF
          </button>
          <button type="button" className="btn btn-outline-success btn-sm"
            onClick={() => download('excel', 'xlsx')}>
            Export Excel
          </button>
        </div>
      </form>

      {error && <div className="alert alert-danger">{error}</div>}
      {!report && !error && <p>Loading...</p>}
      {report && <p className="text-muted small">{report.description}</p>}
            {/* The key clears old insights when the filters change */}
      {report && <AiInsights key={JSON.stringify(applied)} filters={applied} />}

      {report?.sections.map((section) => (
        <div key={section.title} className="mb-4">
          <h2 className="h5">{section.title}</h2>
          <div className="table-responsive">
            <table className="table table-sm table-striped">
              <thead>
                <tr>
                  {section.columns.map((column) => <th key={column}>{column}</th>)}
                </tr>
              </thead>
              <tbody>
                {section.rows.map((row, i) => (
                  <tr key={i}>
                    {row.map((value, j) => (
                      <td key={j}>
                        {section.columns[j].endsWith('(R)') ? money.format(value) : value}
                      </td>
                    ))}
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      ))}
    </>
  )
}

export default ReportsPage
