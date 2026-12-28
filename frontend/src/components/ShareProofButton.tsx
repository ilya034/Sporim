import { useEffect, useState } from 'react'
import { Icon } from './Icon'

interface ShareProofButtonProps {
  shortCode: string
  label?: string
  compact?: boolean
}

export function ShareProofButton({
  shortCode,
  label = 'Поделиться пруфом',
  compact = false,
}: ShareProofButtonProps) {
  const [status, setStatus] = useState<'idle' | 'copied' | 'failed'>('idle')

  useEffect(() => {
    if (status === 'idle') return
    const timer = window.setTimeout(() => setStatus('idle'), 2400)
    return () => window.clearTimeout(timer)
  }, [status])

  async function handleCopy() {
    const url = `${window.location.origin}/p/${encodeURIComponent(shortCode)}`
    try {
      if (navigator.clipboard?.writeText) {
        await navigator.clipboard.writeText(url)
      } else {
        const input = document.createElement('input')
        input.value = url
        input.setAttribute('readonly', '')
        input.style.position = 'fixed'
        input.style.opacity = '0'
        document.body.appendChild(input)
        input.select()
        document.execCommand('copy')
        document.body.removeChild(input)
      }
      setStatus('copied')
    } catch {
      setStatus('failed')
    }
  }

  return (
    <button
      type="button"
      className={`button button-secondary${compact ? ' button-compact' : ''}`}
      onClick={handleCopy}
    >
      <Icon name={status === 'copied' ? 'check' : 'copy'} size={16} />
      {status === 'copied'
        ? 'Ссылка скопирована'
        : status === 'failed'
          ? 'Не удалось скопировать'
          : label}
    </button>
  )
}
