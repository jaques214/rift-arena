import { Component, computed, input, output } from '@angular/core';
import type { Match, MatchSide, MatchTeam } from '@models/match';

export type MatchResult = { match: Match; winner: MatchSide };

type Round = { round: number; title: string; matches: Match[]; resting: MatchTeam[] };

@Component({
  selector: 'app-round-schedule',
  templateUrl: './round-schedule.component.html',
  styleUrls: ['./round-schedule.component.css'],
})
export class RoundScheduleComponent {
  matches = input.required<Match[]>();
  /** Shows each team as a button that picks it as the winner. */
  editable = input(false);
  /** Blocks picking while a result is being saved. */
  busy = input(false);
  resultPicked = output<MatchResult>();

  readonly sides: MatchSide[] = ['A', 'B'];

  rounds = computed<Round[]>(() => {
    const teams = new Map(
      this.matches().flatMap((m) => [m.teamA, m.teamB].map((t) => [t.tag, t] as const)),
    );
    const byRound = new Map<number, Match[]>();
    for (const match of this.matches()) {
      byRound.set(match.round, [...(byRound.get(match.round) ?? []), match]);
    }

    // Playoff rounds carry on from the last regular round; show them numbered from 1.
    const regular = Math.max(...this.matches().map((m) => (m.isPlayoff ? 0 : m.round)));

    return [...byRound].map(([round, matches]) => {
      const isPlayoff = matches[0].isPlayoff;
      const playing = new Set(matches.flatMap((m) => [m.teamA.tag, m.teamB.tag]));
      // In a playoff the others are out, or waiting for the next round, rather than resting.
      const resting = isPlayoff ? [] : [...teams.values()].filter((t) => !playing.has(t.tag));
      const title = isPlayoff ? `Playoff round ${round - regular}` : `Round ${round}`;
      return { round, title, matches, resting };
    });
  });

  team(match: Match, side: MatchSide): MatchTeam {
    return side === 'A' ? match.teamA : match.teamB;
  }

  pick(match: Match, winner: MatchSide) {
    if (match.winner !== winner) {
      this.resultPicked.emit({ match, winner });
    }
  }
}
