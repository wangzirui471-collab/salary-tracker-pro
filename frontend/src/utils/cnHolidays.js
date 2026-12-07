import holidayData from '../../../shared/cn-holidays.json' with { type: 'json' }

export const CN_HOLIDAYS = holidayData.holidays || {}
export const CN_MAKEUP_WORKDAYS = holidayData.makeups || {}

export function getCnHolidayInfo(dateKey) {
  if (CN_HOLIDAYS[dateKey]) {
    return { type: 'holiday', name: CN_HOLIDAYS[dateKey] }
  }
  if (CN_MAKEUP_WORKDAYS[dateKey]) {
    return { type: 'makeup', name: CN_MAKEUP_WORKDAYS[dateKey] }
  }
  return { type: null, name: '' }
}
