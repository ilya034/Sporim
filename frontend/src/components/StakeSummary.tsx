interface StakeSummaryProps {
  stake: number
  coefficient?: number
  balance?: number
}

export function StakeSummary({ stake, coefficient, balance }: StakeSummaryProps) {
  // Коэффициент задан до сотых. Округляем только выплату, как при расчёте на сервере.
  const payout = coefficient === undefined || !Number.isFinite(coefficient) || coefficient < 1 ? null
    : (BigInt(stake) * BigInt(Math.round(coefficient * 100)) + 50n) / 100n
  const profit = payout === null ? null : payout - BigInt(stake)

  return (
    <dl className="stake-summary" aria-label="Расчёт ставки">
      <dt>Коэффициент</dt>
      <dd>{payout === null ? '—' : coefficient?.toLocaleString('ru-RU', { minimumFractionDigits: 2 })}</dd>
      <dt>Выплата при выигрыше</dt>
      <dd>{payout === null ? '—' : `${payout.toLocaleString('ru-RU')} б.`}</dd>
      <dt>Чистая прибыль при выигрыше</dt>
      <dd className={profit !== null && profit > 0n ? 'stake-profit' : undefined}>
        {profit === null ? '—' : `${profit > 0n ? '+' : ''}${profit.toLocaleString('ru-RU')} б.`}
      </dd>
      {balance !== undefined && <>
        <dt className="stake-balance">Баланс после ставки</dt>
        <dd className="stake-balance">{(balance - stake).toLocaleString('ru-RU')} б.</dd>
      </>}
    </dl>
  )
}
