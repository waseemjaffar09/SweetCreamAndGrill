import { Component, inject } from '@angular/core';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatRadioModule } from '@angular/material/radio';
import { MatSelectModule } from '@angular/material/select';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatDialog } from '@angular/material/dialog';
import { ConfirmDialog, Price, StatePanel, FieldErrors } from '../shared/components/feedback';
import { CustomerHeader, CustomerFooter } from '../layouts/customer';
@Component({
  imports: [MatCheckboxModule, MatRadioModule, MatSelectModule, MatInputModule, MatProgressSpinnerModule, Price, StatePanel, FieldErrors, CustomerHeader, CustomerFooter],
  templateUrl: './design-preview.html',
  styles: `
    .swatch { display:inline-block; width:2rem; height:2rem; border:1px solid var(--scg-strong); border-radius:var(--scg-sm); }
    .samples { display:grid; grid-template-columns:repeat(auto-fit,minmax(min(100%,16rem),1fr)); gap:var(--s16); }
    .admin-example { background:var(--scg-alt); border:1px solid var(--scg-border); border-radius:var(--scg-lg); padding:var(--s8); }
  `
})
export class DesignPreview {
  private dialog = inject(MatDialog);
  palette = ['primary', 'hover', 'pressed', 'light', 'header', 'footer', 'background', 'surface', 'alt', 'text', 'heading', 'muted', 'white', 'border', 'strong', 'disabled', 'disabled-text', 'success', 'warning', 'error', 'info'];
  open() {
    this.dialog.open(ConfirmDialog, {
      data: { title: 'Confirm selection?', message: 'Preview only. No order will be changed.' },
      width:'440px',maxWidth:'calc(100vw - 32px)',
      ariaLabel: 'Confirm selection'
    })
  }
}
