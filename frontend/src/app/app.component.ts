import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterModule } from '@angular/router';
import { ToastComponent } from './shared/components/toast/toast.component';

@Component({
  selector: 'dc-root',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterModule, ToastComponent],
  template: `
    <dc-toast />
    <router-outlet />
  `,
  styles: [`:host { display: block; height: 100dvh; }`],
})
export class AppComponent {}
