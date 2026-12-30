export type MatchSide = 'A' | 'B';

/** teamId is null if the team has been deleted since; tags are unique within a tournament. */
export type MatchTeam = {
  teamId: number | null;
  name: string;
  tag: string;
};

export type Match = {
  matchId: number;
  round: number;
  isPlayoff: boolean;
  teamA: MatchTeam;
  teamB: MatchTeam;
  winner: MatchSide | null;
};

/** Teams that are still tied share a position. */
export type Standing = {
  position: number;
  tag: string;
  played: number;
  won: number;
  lost: number;
  points: number;
};
