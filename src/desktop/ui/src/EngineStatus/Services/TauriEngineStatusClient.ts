import { invokeAction } from "../../Actions/Services/invokeAction";
import type { EngineStatusClient } from "../Interfaces/EngineStatusClient";

export class TauriEngineStatusClient implements EngineStatusClient {
  async checkStatus(): Promise<void> {
    await invokeAction<void>("engine_check_status");
  }
}
