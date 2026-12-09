import http from '@/api/http'
import type { AiWeights } from '@/types/rules'

/** Độ khôn quái (docs/rules/admin.md#độ-khôn-quái): server chỉ tính, không lưu. Lưu qua khoá `mob_ai` hay `mobs`. */
export const AdminMobAiService = {
  /** Độ khôn % (0–100, một số lẻ) của từng bộ trọng số, cùng thứ tự. */
  async smartness(weights: AiWeights[]): Promise<number[]> {
    const { data } = await http.post<{ smart: number[] }>('/config/mob-ai/smartness', { weights })
    return data.smart
  },
  /** Bộ trọng số cùng tính cách với `base` có độ khôn gần `smart` % nhất, kèm độ khôn thật của nó. */
  async weights(base: AiWeights, smart: number): Promise<{ ai: AiWeights; smart: number }> {
    const { data } = await http.post<{ ai: AiWeights; smart: number }>('/config/mob-ai/weights', { base, smart })
    return data
  },
}
