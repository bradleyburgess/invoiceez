import { describe, expect, it } from "vitest";
import { blankUuid } from "../../app/utils/uuid";
import { BLANKUUID } from "../../app/utils/constants";

describe("blank UUID helpers", () => {
  it("return the same sentinel value", () => {
    expect(blankUuid()).toBe(BLANKUUID);
    expect(BLANKUUID).toBe("00000000-0000-0000-0000-000000000000");
  });
});
