import type { FieldInput } from "../shared/utils";
import type { User } from "./user";

export type LinkedAccount = {
  puuid?: string;
  gameName?: string;
  tagLine?: string;
  /** Riot ID as "GameName#TagLine". */
  username?: string;
  profileIconID?: number;
  summonerLevel?: number;
  rank?: string;
  region?: string;
  validated?: boolean;
  /** Profile icon to equip to prove ownership; set until the account is validated. */
  verificationIconId?: number | null;
  user?: User;
};

export const accountFields = (): FieldInput[] => [
  {
    id: "gameName",
    name: "gameName",
    type: "text",
    label: "Riot ID game name",
    placeholder: "e.g. Faker",
    iconLabel: "account circle icon",
    icon: "account_circle",
  },
  {
    id: "tagLine",
    name: "tagLine",
    type: "text",
    label: "Tag",
    placeholder: "e.g. KR1 (without #)",
    iconLabel: "tag icon",
    icon: "tag",
  },
  {
    id: "region",
    name: "region",
    placeholder: "Select region",
    type: "select",
    label: "Region",
    value: "region",
    iconLabel: "place icon",
    icon: "place",
    values: [
      "br1",
      "eun1",
      "euw1",
      "jp1",
      "kr",
      "la1",
      "la2",
      "me1",
      "na1",
      "oc1",
      "ru",
      "sg2",
      "tr1",
      "tw2",
      "vn2",
    ],
  },
];
