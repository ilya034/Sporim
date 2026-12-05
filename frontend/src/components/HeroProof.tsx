import { useRef, type PointerEvent } from 'react'
import { Icon } from './Icon'

export function HeroProof() {
  const stage = useRef<HTMLDivElement>(null)

  function tilt(event: PointerEvent<HTMLDivElement>) {
    if (event.pointerType !== 'mouse' || matchMedia('(prefers-reduced-motion: reduce)').matches) return
    const bounds = event.currentTarget.getBoundingClientRect()
    event.currentTarget.style.setProperty('--tilt-x', `${(0.5 - (event.clientY - bounds.top) / bounds.height) * 10}deg`)
    event.currentTarget.style.setProperty('--tilt-y', `${((event.clientX - bounds.left) / bounds.width - 0.5) * 12}deg`)
  }

  function reset() {
    stage.current?.style.removeProperty('--tilt-x')
    stage.current?.style.removeProperty('--tilt-y')
  }

  return (
    <div className="hero-proof" ref={stage} aria-hidden="true" onPointerMove={tilt} onPointerLeave={reset}>
      <div className="proof-card-stack">
        <div className="proof-card proof-card-back" />
        <div className="proof-card proof-card-front">
          <svg className="proof-outline" viewBox="0 0 360 264" fill="none" preserveAspectRatio="none">
            <rect x="1" y="1" width="358" height="262" rx="14" pathLength="100" />
          </svg>
          <span className="proof-label"><Icon name="check" size={16} /> ПРОГНОЗ ЗАФИКСИРОВАН</span>
          <strong>Team Spirit<br />победит</strong>
          <div className="proof-score"><span>Да</span><b>62%</b></div>
          <div className="proof-footer">
            <span className="proof-time">21.11.2026 · 18:42</span>
            <Icon name="check" size={20} />
          </div>
        </div>
      </div>
      <span className="proof-caption">Демонстрация прогноза</span>
    </div>
  )
}
